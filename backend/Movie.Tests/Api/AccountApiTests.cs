using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Dto.Auth;
using Movie.Dto.Token;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

public class AccountApiTests(MovieApiFactory factory) : ApiTest(factory)
{
    private const string Register = "/api/Account/register";
    private const string Login = "/api/Account/login";

    // ---- register ----

    [Fact]
    public async Task Register_creates_a_normal_user_and_signs_them_in()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(Register, NewUser());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(900, (await response.Content.ReadFromJsonAsync<TokenDto>())!.ExpiresIn);

        AppUser user = await Database.QueryAsync(db => db.Users.SingleAsync());
        Assert.Equal(("ivan", "ivan@example.com"), (user.UserName, user.Email));
        Assert.DoesNotContain(MovieApiFactory.Password, user.PasswordHash);
        Assert.Equal(["User"], await Database.QueryAsync(db => db.UserRoles
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name).ToListAsync()));
    }

    [Fact]
    public async Task Refresh_cookie_cannot_be_read_by_scripts_or_sent_by_other_sites()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(Register, NewUser());

        string cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.StartsWith("refreshtoken=", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("path=/api", cookie);
    }

    [Theory]
    [InlineData("ivan", "other@example.com", "Username already exists")]
    [InlineData("IVAN", "other@example.com", "Username already exists")]
    [InlineData("other", "ivan@example.com", "Email already exists")]
    [InlineData("other", "IVAN@EXAMPLE.COM", "Email already exists")]
    public async Task Register_refuses_a_name_or_email_that_is_taken(string username, string email, string message)
    {
        await SignInAsync("ivan");

        HttpResponseMessage response = await Client.PostAsJsonAsync(Register, NewUser(username, email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
        Assert.Equal(1, await Database.QueryAsync(db => db.Users.CountAsync()));
    }

    [Theory]
    [InlineData("ab", "a@example.com", MovieApiFactory.Password, "Username")]
    [InlineData("has space", "a@example.com", MovieApiFactory.Password, "Username")]
    [InlineData("<script>", "a@example.com", MovieApiFactory.Password, "Username")]
    [InlineData("ivan", "not-an-email", MovieApiFactory.Password, "Email")]
    [InlineData("ivan", "a@example.com", "short", "Password")]
    [InlineData(null, "a@example.com", MovieApiFactory.Password, "Username")]
    [InlineData("ivan", null, MovieApiFactory.Password, "Email")]
    [InlineData("ivan", "a@example.com", null, "Password")]
    public async Task Register_refuses_invalid_data_and_names_the_field(string? username, string? email, string? password, string field)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(Register, new { username, email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{field}\"", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, await Database.QueryAsync(db => db.Users.CountAsync()));
    }

    // ---- login ----

    [Fact]
    public async Task Login_works_and_remembers_when()
    {
        await SignInAsync();
        await Database.QueryAsync(db => db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.LastLogInAt, (DateTime?)null)));

        HttpResponseMessage response = await LoginAsync(MovieApiFactory.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(await Database.QueryAsync(db => db.Users.Select(u => u.LastLogInAt).SingleAsync()));
    }

    [Fact]
    public async Task Login_does_not_reveal_whether_the_email_exists()
    {
        await SignInAsync();

        HttpResponseMessage wrongPassword = await LoginAsync("Wr0ng!Password");
        HttpResponseMessage unknownEmail = await LoginAsync("Wr0ng!Password", "nobody@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_locks_the_account_after_too_many_wrong_passwords()
    {
        await SignInAsync();
        for (int i = 0; i < 3; i++)
            await LoginAsync("Wr0ng!Password");

        HttpResponseMessage response = await LoginAsync(MovieApiFactory.Password);

        Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
    }

    // ---- sessions ----

    [Fact]
    public async Task Refresh_gives_a_new_access_token_that_works()
    {
        SignedInUser user = await SignInAsync();

        HttpResponseMessage response = await user.Client.PostAsync("/api/Token/refresh", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TokenDto token = (await response.Content.ReadFromJsonAsync<TokenDto>())!;
        Assert.NotEqual(user.AccessToken, token.Token);
        user.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/Account/profile")).StatusCode);
    }

    [Fact]
    public async Task Refresh_without_a_valid_cookie_is_refused()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsync("/api/Token/refresh", null)).StatusCode);

        HttpRequestMessage forged = new(HttpMethod.Post, "/api/Token/refresh");
        forged.Headers.Add("Cookie", "refreshToken=made-up");
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(forged)).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        SignedInUser user = await SignInAsync();

        Assert.Equal(HttpStatusCode.OK, (await user.Client.PostAsync("/api/Account/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.PostAsync("/api/Token/refresh", null)).StatusCode);
        Assert.NotNull(await Database.QueryAsync(db => db.RefreshTokens.Select(t => t.RevokedAt).SingleAsync()));
    }

    [Fact]
    public async Task Logout_without_a_session_is_fine()
        => Assert.Equal(HttpStatusCode.OK, (await Client.PostAsync("/api/Account/logout", null)).StatusCode);

    [Fact]
    public async Task Logout_all_ends_every_session_of_the_user()
    {
        SignedInUser user = await SignInAsync();
        await LoginAsync(MovieApiFactory.Password);

        Assert.Equal(HttpStatusCode.OK, (await user.Client.PostAsync("/api/Account/logout-all", null)).StatusCode);

        Assert.Equal(2, await Database.QueryAsync(db => db.RefreshTokens.CountAsync(t => t.RevokedAt != null)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsync("/api/Account/logout-all", null)).StatusCode);
    }

    // ---- profile ----

    [Fact]
    public async Task Profile_shows_the_signed_in_user()
    {
        SignedInUser user = await SignInAsync();

        ProfileDataDto profile = (await user.Client.GetFromJsonAsync<ProfileDataDto>("/api/Account/profile"))!;

        Assert.Equal(("ivan", "ivan@example.com"), (profile.Username, profile.Email));
        Assert.Null(profile.UserImageBlobUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    [InlineData("eyJhbGciOiJub25lIn0.eyJzdWIiOiIxIn0.")] // unsigned token
    public async Task Profile_needs_a_valid_token(string? token)
    {
        if (token != null)
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/Account/profile")).StatusCode);
    }

    [Fact]
    public async Task Changed_token_is_refused()
    {
        SignedInUser user = await SignInAsync();
        string[] parts = user.AccessToken.Split('.');
        string payload = parts[1][..^2] + (parts[1].EndsWith("AA") ? "BB" : "AA");
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{parts[0]}.{payload}.{parts[2]}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/Account/profile")).StatusCode);
    }

    [Fact]
    public async Task Profile_of_a_deleted_user_is_not_found()
    {
        SignedInUser user = await SignInAsync();
        await Database.QueryAsync(db => db.Users.ExecuteDeleteAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.GetAsync("/api/Account/profile")).StatusCode);
    }

    // ---- profile picture ----

    [Fact]
    public async Task Picture_is_uploaded_under_a_new_name_and_saved_to_the_profile()
    {
        SignedInUser user = await SignInAsync();

        HttpResponseMessage response = await UploadAsync(user.Client, 50_000);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        UploadedBlob blob = Assert.Single(Factory.Blobs.Uploads);
        Assert.Equal(("user-profile", "image/jpeg", 50_000), (blob.Container, blob.ContentType, blob.Content.Length));
        Assert.True(Guid.TryParse(Path.GetFileNameWithoutExtension(blob.Name), out _));
        Assert.Contains(blob.Url, await response.Content.ReadAsStringAsync());
        Assert.Equal(blob.Url, (await user.Client.GetFromJsonAsync<ProfileDataDto>("/api/Account/profile"))!.UserImageBlobUrl);
    }

    [Fact]
    public async Task New_picture_deletes_the_old_one()
    {
        SignedInUser user = await SignInAsync();
        await UploadAsync(user.Client, 1_000);
        string old = Factory.Blobs.Uploads.Single().Url;

        await UploadAsync(user.Client, 2_000);

        Assert.Equal(old, Assert.Single(Factory.Blobs.Deleted));
    }

    [Theory]
    [InlineData(2 * 1024 * 1024, "me.jpg", HttpStatusCode.OK)]
    [InlineData(2 * 1024 * 1024 + 1, "me.jpg", HttpStatusCode.BadRequest)]
    [InlineData(1_000, "me.exe", HttpStatusCode.BadRequest)]
    [InlineData(0, "me.jpg", HttpStatusCode.BadRequest)]
    public async Task Picture_must_be_a_real_image_of_at_most_2_MB(int size, string name, HttpStatusCode expected)
    {
        SignedInUser user = await SignInAsync();

        Assert.Equal(expected, (await UploadAsync(user.Client, size, name)).StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, Factory.Blobs.Uploads.Count);
    }

    [Fact]
    public async Task Profile_keeps_the_old_picture_when_storage_fails()
    {
        SignedInUser user = await SignInAsync();
        await UploadAsync(user.Client, 1_000);
        string old = Factory.Blobs.Uploads.Single().Url;
        Factory.Blobs.UploadError = new InvalidOperationException("secret storage details");

        HttpResponseMessage response = await UploadAsync(user.Client, 1_000);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
        Assert.Equal(old, (await user.Client.GetFromJsonAsync<ProfileDataDto>("/api/Account/profile"))!.UserImageBlobUrl);
        Assert.Empty(Factory.Blobs.Deleted);
    }

    private static RegisterDto NewUser(string username = "ivan", string email = "ivan@example.com")
        => new() { Username = username, Email = email, Password = MovieApiFactory.Password };

    private Task<HttpResponseMessage> LoginAsync(string password, string email = "ivan@example.com")
        => Client.PostAsJsonAsync(Login, new LoginUserDto { Email = email, Password = password });

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, int size, string name = "me.jpg")
    {
        byte[] content = new byte[size];
        if (size > 2)
            new byte[] { 0xFF, 0xD8, 0xFF }.CopyTo(content, 0);

        MultipartFormDataContent form = new() { { new ByteArrayContent(content), "ProfilePicture", name } };
        return client.PutAsync("/api/Account/profile-picture", form);
    }
}
