using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Movie.Data.Entities;
using Movie.Dto.Token;
using Movie.Services.Interfaces;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class TokenServiceTests(MovieApiFactory factory) : ApiTest(factory)
{
    private readonly AppUser _user = TestData.User();

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await Database.SeedAsync(_user);
    }

    [Fact]
    public async Task Access_token_says_who_the_user_is_and_expires_in_15_minutes()
    {
        TokenDto token = await WithServiceAsync<IServiceProvider, TokenDto>(async services =>
        {
            UserManager<AppUser> users = services.GetRequiredService<UserManager<AppUser>>();
            AppUser user = (await users.FindByIdAsync(_user.Id.ToString()))!;
            await users.AddToRoleAsync(user, "Admin");
            return await services.GetRequiredService<ITokenService>().CreateAccessTokenAsync(user);
        });

        JsonWebToken jwt = new(token.Token);
        Assert.Equal(_user.Id.ToString(), jwt.Subject);
        Assert.Equal("ivan", jwt.GetClaim("unique_name").Value);
        Assert.Equal("Admin", jwt.GetClaim("role").Value);
        Assert.Equal(900, token.ExpiresIn);
        Assert.Equal(DateTime.UtcNow.AddMinutes(15), jwt.ValidTo, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Refresh_token_is_saved_only_as_a_hash()
    {
        string token = await CreateAsync();

        RefreshToken saved = Assert.Single(await SavedAsync());
        Assert.NotEqual(token, saved.TokenHash);
        Assert.Equal(64, saved.TokenHash.Length);
        Assert.Equal("10.0.0.1", saved.CreatedByIp);
        Assert.Equal(saved.CreatedAt.AddHours(168), saved.ExpiresAt, TimeSpan.FromSeconds(1));
        Assert.Equal(saved.CreatedAt.AddDays(30), saved.AbsoluteExpiresAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Refresh_replaces_the_old_token_with_a_new_one_in_the_same_family()
    {
        string old = await CreateAsync();

        (TokenDto access, RefreshTokenDto refresh)? result = await RefreshAsync(old);

        Assert.NotNull(result);
        Assert.NotEqual(old, result.Value.refresh.Token);
        List<RefreshToken> saved = await SavedAsync();
        RefreshToken replaced = saved.Single(t => t.RevokedAt != null);
        RefreshToken current = saved.Single(t => t.RevokedAt == null);
        Assert.Equal(current.Id, replaced.ReplacedByTokenId);
        Assert.Equal(replaced.FamilyId, current.FamilyId);
        Assert.Equal(replaced.AbsoluteExpiresAt, current.AbsoluteExpiresAt);
    }

    [Fact]
    public async Task Unknown_or_expired_token_cannot_be_refreshed()
    {
        string expired = await CreateAsync();
        await ChangeAsync(s => s.SetProperty(t => t.ExpiresAt, DateTime.UtcNow.AddSeconds(-1)));

        Assert.Null(await RefreshAsync(expired));
        Assert.Null(await RefreshAsync("made-up"));
    }

    [Fact]
    public async Task Old_token_still_works_for_a_moment_so_two_tabs_can_refresh_together()
    {
        string old = await CreateAsync();
        await RefreshAsync(old);

        Assert.NotNull(await RefreshAsync(old));
    }

    [Fact]
    public async Task Reusing_an_old_token_later_signs_out_the_whole_family()
    {
        string stolen = await CreateAsync();
        string current = (await RefreshAsync(stolen))!.Value.Refresh.Token;
        await ChangeAsync(s => s.SetProperty(t => t.RevokedAt, t => t.RevokedAt == null ? null : DateTime.UtcNow.AddMinutes(-5)));

        Assert.Null(await RefreshAsync(stolen));

        Assert.All(await SavedAsync(), t => Assert.NotNull(t.RevokedAt));
        Assert.Null(await RefreshAsync(current));
    }

    [Fact]
    public async Task New_token_never_lives_longer_than_the_absolute_limit()
    {
        string token = await CreateAsync();
        DateTime limit = DateTime.UtcNow.AddHours(2);
        await ChangeAsync(s => s.SetProperty(t => t.AbsoluteExpiresAt, limit));

        RefreshTokenDto refreshed = (await RefreshAsync(token))!.Value.Refresh;

        Assert.InRange(refreshed.ExpiresIn, 7100, 7200);
    }

    [Fact]
    public async Task Cancel_ends_one_session_and_cancel_all_ends_every_session_of_that_user()
    {
        AppUser other = TestData.User("maria");
        await Database.SeedAsync(other);
        string phone = await CreateAsync();
        string laptop = await CreateAsync();
        string marias = await CreateAsync(other.Id);

        await CancelAsync(s => s.CancelTokenAsync(phone));
        Assert.Null(await RefreshAsync(phone));
        Assert.NotNull(await RefreshAsync(laptop));

        await CancelAsync(s => s.CancelAllTokensAsync(_user.Id));
        Assert.Null(await RefreshAsync(laptop));
        Assert.NotNull(await RefreshAsync(marias));
    }

    [Fact]
    public async Task Cancelling_an_unknown_token_does_nothing()
    {
        string token = await CreateAsync();

        await CancelAsync(s => s.CancelTokenAsync("made-up"));

        Assert.NotNull(await RefreshAsync(token));
    }

    private async Task<string> CreateAsync(Guid? userId = null)
        => (await WithServiceAsync<ITokenService, RefreshTokenDto>(s =>
            s.CreateRefreshTokenAsync(userId ?? _user.Id, IPAddress.Parse("10.0.0.1")))).Token;

    private Task<(TokenDto Access, RefreshTokenDto Refresh)?> RefreshAsync(string token)
        => WithServiceAsync<ITokenService, (TokenDto, RefreshTokenDto)?>(s => s.RefreshAsync(token, "10.0.0.2"));

    private Task CancelAsync(Func<ITokenService, Task> action)
        => WithServiceAsync<ITokenService, bool>(async s => { await action(s); return true; });

    private Task ChangeAsync(Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<RefreshToken>> change)
        => Database.QueryAsync(db => db.RefreshTokens.ExecuteUpdateAsync(change));

    private Task<List<RefreshToken>> SavedAsync()
        => Database.QueryAsync(db => db.RefreshTokens.AsNoTracking().ToListAsync());
}
