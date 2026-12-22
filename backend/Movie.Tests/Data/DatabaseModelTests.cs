using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Tests.Support;

namespace Movie.Tests.Data;

/// <summary>Rules that live in the database itself.</summary>
public class DatabaseModelTests(TestDatabase database) : DatabaseTest(database)
{
    [Fact]
    public void Migrations_match_the_entities() => Assert.False(Context.Database.HasPendingModelChanges(),
        "An entity changed without a migration. Run: dotnet ef migrations add <Name> --project Movie.Data --startup-project Movie.Api");

    [Fact]
    public async Task Deleting_a_user_keeps_their_request_logs()
    {
        AppUser user = TestData.User();
        await Database.SeedAsync(user, new RequestLog
        {
            TraceId = "1", Method = "GET", Path = "/", Endpoint = "x", User = user
        });

        await Context.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();

        RequestLog log = await Database.QueryAsync(db => db.RequestLogs.SingleAsync());
        Assert.Null(log.UserId);
    }

    [Fact]
    public async Task Deleting_a_movie_keeps_its_genre_and_director()
    {
        MovieEntity movie = TestData.Movie();
        movie.MoviesGenres.Add(new MoviesGenres { Genre = TestData.Genre() });
        movie.MoviesDirectors.Add(new MoviesDirectors { Director = TestData.Director() });
        await Database.SeedAsync(movie);

        await Context.Movies.ExecuteDeleteAsync();

        Assert.Equal(0, await Context.MoviesGenres.CountAsync());
        Assert.Equal(1, await Context.Genres.CountAsync());
        Assert.Equal(1, await Context.Directors.CountAsync());
    }

    [Fact]
    public async Task Two_refresh_tokens_cannot_have_the_same_hash()
    {
        AppUser user = TestData.User();

        await Assert.ThrowsAsync<DbUpdateException>(() => Database.SeedAsync(Token(user), Token(user)));
    }

    private static RefreshToken Token(AppUser user) => new() { User = user, TokenHash = "same" };
}
