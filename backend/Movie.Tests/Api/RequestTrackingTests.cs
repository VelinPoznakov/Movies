using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Dto.Auth;
using Movie.Dto.Comments;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

public class RequestTrackingTests(MovieApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Saves_who_asked_for_what_and_what_they_got()
    {
        await Database.SeedAsync(TestData.Movie());
        SignedInUser user = await SignInAsync();
        user.Client.DefaultRequestHeaders.UserAgent.ParseAdd("TestBrowser/1.0");

        await user.Client.PostAsJsonAsync("/api/Comment/create?from=test", new CreateCommentDto { Content = "Great!", MovieId = 1 });

        RequestLog log = (await FindLogAsync("/api/Comment/create"))!;
        Assert.Equal(("POST", "?from=test", 200), (log.Method, log.QueryString, log.StatusCode));
        Assert.Equal((user.Id, MovieApiFactory.ClientIp, "TestBrowser/1.0"), (log.UserId, log.IpAddress, log.Browser));
        Assert.Equal("""{"content":"Great!","movieId":1}""", log.RequestBody);
        Assert.StartsWith("application/json", log.RequestContentType);
        Assert.Contains("CommentController", log.Endpoint);
        Assert.NotEmpty(log.TraceId);
        Assert.True(log.DurationMs >= 0);
        Assert.Equal(DateTime.UtcNow, log.StartedAt, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Saves_the_response_of_a_visitor()
    {
        await Database.SeedAsync(TestData.Genre("Crime"));

        string response = await Client.GetStringAsync("/api/Genre/all");

        RequestLog log = (await FindLogAsync("/api/Genre/all"))!;
        Assert.Equal(response, log.ResponseBody);
        Assert.StartsWith("application/json", log.ResponseContentType);
        Assert.Null(log.UserId);
    }

    [Fact]
    public async Task Saves_requests_that_fail_validation_or_find_nothing()
    {
        SignedInUser user = await SignInAsync();

        await user.Client.PostAsJsonAsync("/api/Comment/create", new { content = "x", movieId = 1 });
        await Client.GetAsync("/api/Movies/99");

        Assert.Equal(400, (await FindLogAsync("/api/Comment/create"))!.StatusCode);
        Assert.Equal(404, (await FindLogAsync("/api/Movies/99"))!.StatusCode);
    }

    [Fact]
    public async Task Never_saves_passwords_or_tokens()
    {
        SignedInUser user = await SignInAsync();
        await Client.PostAsJsonAsync("/api/Account/login",
            new LoginUserDto { Email = "ivan@example.com", Password = MovieApiFactory.Password });
        await user.Client.PostAsync("/api/Token/refresh", null);
        await user.Client.GetAsync("/api/Account/profile");

        foreach (string path in new[] { "/api/Account/register", "/api/Account/login", "/api/Token/refresh", "/api/Account/profile" })
        {
            RequestLog log = (await FindLogAsync(path))!;
            Assert.Equal(200, log.StatusCode);
            Assert.Null(log.RequestBody);
            Assert.Null(log.ResponseBody);
        }
    }

    [Fact]
    public async Task A_log_that_cannot_be_saved_does_not_break_the_request()
    {
        Client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", new string('x', 500)); // the column holds 200

        HttpResponseMessage response = await Client.GetAsync("/api/Genre/all");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(await FindLogAsync("/api/Genre/all", timeoutMs: 500));
    }

    [KnownBugFact("The filter shares the DbContext with the endpoint. When the endpoint's own save fails, saving the log repeats the failed save, so failed requests are missing from RequestLogs.")]
    public async Task Saves_requests_whose_own_save_failed()
    {
        await Database.SeedAsync(TestData.Movie());
        SignedInUser user = await SignInAsync();

        // PostgreSQL text cannot hold the character U+0000, so saving this comment fails.
        HttpResponseMessage response = await user.Client.PostAsJsonAsync("/api/Comment/create",
            new CreateCommentDto { Content = "Hello \0 there", MovieId = 1 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(500, (await FindLogAsync("/api/Comment/create", timeoutMs: 2000))?.StatusCode);
    }
}
