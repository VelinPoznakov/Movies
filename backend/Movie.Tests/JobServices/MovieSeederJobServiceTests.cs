using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Movie.Data.Entities;
using Movie.Data.Entities.Enums;
using Movie.Dto.TMDB.Cast;
using Movie.Dto.TMDB.Genre;
using Movie.Dto.TMDB.ProductionCompany;
using Movie.JobServices.JobServices;
using Movie.Tests.Support;

namespace Movie.Tests.JobServices;

public class MovieSeederJobServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly FakeTmdb _tmdb = new();
    private readonly FakeBlobHandler _blobs = new();

    [Fact]
    public async Task Saves_a_movie_with_everything_connected_to_it()
    {
        Discover(949);
        _tmdb.AddMovie(949, m =>
        {
            m.Title = "Heat";
            m.ImdbId = "tt0113277";
            m.Budget = 60_000_000;
            m.Status = "Post Production";
            m.PosterPath = "/poster.jpg";
            m.BackdropPath = "/back.png";
            m.GenreResponseDtos = [new() { TmdbId = 80, Name = "Crime" }];
            m.ProductionCompanies = [new() { TmdbId = 174, Name = "Warner", LogoPath = "/logo.png" }];
            m.CreditsDto.Crew =
            [
                new() { TmdbId = 638, Name = "Michael Mann", Job = "Director", ProfilePath = "/mann.jpg" },
                new() { TmdbId = 1, Name = "Someone", Job = "Editor" }
            ];
        });

        await RunAsync();

        MovieEntity movie = Assert.Single(await SavedMoviesAsync());
        Assert.Equal(("Heat", 949L, "tt0113277", MovieStatus.PostProduction),
            (movie.Title, movie.TmdbId, movie.ImdbId, movie.Status));
        Assert.Equal(new DateTime(2020, 2, 3, 0, 0, 0, DateTimeKind.Utc), movie.ReleaseDate);
        Assert.Equal("Crime", Assert.Single(movie.MoviesGenres).Genre.Name);
        Assert.Equal("Michael Mann", Assert.Single(movie.MoviesDirectors).Director.Name);
        Assert.Equal("Warner", Assert.Single(movie.MoviesProducerCompanies).ProducerCompany.Name);

        Assert.StartsWith("https://blobs.test/posters/", movie.PosterBlobName);
        Assert.StartsWith("https://blobs.test/backdrops/", movie.BackDroopPoster);
        Assert.Equal(["w1280/back.png", "w185/mann.jpg", "w500/poster.jpg", "w92/logo.png"], _tmdb.ImageCalls.Order());
        Assert.Equal("image/jpeg", _blobs.Uploads.Single(u => u.Container == "posters").ContentType);
        Assert.Equal("image/png", _blobs.Uploads.Single(u => u.Container == "backdrops").ContentType);
    }

    [Fact]
    public async Task Running_twice_does_not_create_duplicates_or_download_again()
    {
        Discover(1, 2);
        _tmdb.AddMovie(1);
        _tmdb.AddMovie(2);

        await RunAsync();
        int calls = _tmdb.DetailCalls.Count;
        await RunAsync();

        Assert.Equal(2, (await SavedMoviesAsync()).Count);
        Assert.Equal(calls, _tmdb.DetailCalls.Count);
    }

    [Fact]
    public async Task Movies_share_the_same_genre_director_and_company()
    {
        Discover(1, 2);
        foreach (long id in new long[] { 1, 2 })
            _tmdb.AddMovie(id, m =>
            {
                m.GenreResponseDtos = [new() { TmdbId = 80, Name = "Crime" }, new() { TmdbId = 80, Name = "Crime" }];
                m.ProductionCompanies = [new() { TmdbId = 174, Name = "Warner" }];
                m.CreditsDto.Crew = [new() { TmdbId = 638, Name = "Mann", Job = "Director" }];
            });

        await RunAsync();

        Assert.Equal(2, (await SavedMoviesAsync()).Count);
        Assert.Equal(1, await Database.QueryAsync(db => db.Genres.CountAsync()));
        Assert.Equal(1, await Database.QueryAsync(db => db.Directors.CountAsync()));
        Assert.Equal(1, await Database.QueryAsync(db => db.ProducerCompanies.CountAsync()));
    }

    [Fact]
    public async Task Fills_a_missing_picture_of_an_existing_director_and_company()
    {
        await Database.SeedAsync(TestData.Director("Mann", 638), TestData.Company("Warner", 174));
        Discover(1);
        _tmdb.AddMovie(1, m =>
        {
            m.ProductionCompanies = [new() { TmdbId = 174, Name = "Warner", LogoPath = "/logo.png" }];
            m.CreditsDto.Crew = [new() { TmdbId = 638, Name = "Mann", Job = "Director", ProfilePath = "/mann.jpg" }];
        });

        await RunAsync();

        Assert.NotNull(await Database.QueryAsync(db => db.Directors.Select(d => d.ProfilePath).SingleAsync()));
        Assert.NotNull(await Database.QueryAsync(db => db.ProducerCompanies.Select(c => c.LogoPath).SingleAsync()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a date")]
    public async Task Skips_a_movie_without_a_valid_release_date(string? date)
    {
        Discover(1, 2);
        _tmdb.AddMovie(1, m => m.ReleaseDate = date);
        _tmdb.AddMovie(2);

        await RunAsync();

        Assert.Equal(2, Assert.Single(await SavedMoviesAsync()).TmdbId);
    }

    [Fact]
    public async Task Unknown_status_is_saved_as_unknown()
    {
        Discover(1);
        _tmdb.AddMovie(1, m => m.Status = "Something New");

        await RunAsync();

        Assert.Equal(MovieStatus.Unknown, Assert.Single(await SavedMoviesAsync()).Status);
    }

    [Fact]
    public async Task Movie_is_saved_without_a_poster_when_the_image_is_missing()
    {
        Discover(1);
        _tmdb.AddMovie(1, m => m.PosterPath = "/gone.jpg");
        _tmdb.MissingImages.Add("w500/gone.jpg");

        await RunAsync();

        Assert.Null(Assert.Single(await SavedMoviesAsync()).PosterBlobName);
    }

    [Fact]
    public async Task Tries_again_after_a_temporary_error()
    {
        Discover(1);
        _tmdb.AddMovie(1);
        _tmdb.DetailErrors.Enqueue(new HttpRequestException("network"));
        _tmdb.DetailErrors.Enqueue(new HttpRequestException("network"));

        await RunAsync();

        Assert.Single(await SavedMoviesAsync());
        Assert.Equal(3, _tmdb.DetailCalls.Count);
    }

    [Fact]
    public async Task Gives_up_after_three_errors_and_continues_with_the_next_movie()
    {
        Discover(1, 2);
        _tmdb.AddMovie(1);
        _tmdb.AddMovie(2);
        for (int i = 0; i < 3; i++)
            _tmdb.DetailErrors.Enqueue(new HttpRequestException("network"));

        await RunAsync();

        Assert.Equal(2, Assert.Single(await SavedMoviesAsync()).TmdbId);
    }

    [Fact]
    public async Task Reads_every_page_but_never_more_than_tmdb_allows()
    {
        for (int page = 1; page <= 501; page++)
            _tmdb.DiscoverPages[page] = [];
        _tmdb.ReportedTotalPages = 900;

        await RunAsync();

        Assert.Equal(Enumerable.Range(1, 500), _tmdb.DiscoverCalls.Select(c => c.Page));
    }

    [Fact]
    public async Task Splits_the_dates_into_years_without_gaps_or_overlap()
    {
        DateOnly start = Today.AddYears(-2).AddDays(-10);

        await RunAsync(start);

        Assert.Equal(3, _tmdb.DiscoverCalls.Count);
        Assert.Equal(Today, _tmdb.DiscoverCalls[0].To);
        Assert.Equal(start, _tmdb.DiscoverCalls[^1].From);
        for (int i = 1; i < _tmdb.DiscoverCalls.Count; i++)
            Assert.Equal(_tmdb.DiscoverCalls[i - 1].From.AddDays(-1), _tmdb.DiscoverCalls[i].To);
    }

    [KnownBugFact("The seeder ignores the cancellation token, so it keeps working while the app is trying to stop.")]
    public async Task Stops_when_the_app_is_stopping()
    {
        Discover(1);
        _tmdb.AddMovie(1);

        try
        {
            await Job(Today).ExecuteAsync(new CancellationToken(canceled: true));
        }
        catch (OperationCanceledException)
        {
        }

        Assert.Empty(await SavedMoviesAsync());
    }

    private void Discover(params long[] ids) => _tmdb.DiscoverPages[1] = ids;

    private Task RunAsync(DateOnly? from = null) => Job(from ?? Today).ExecuteAsync(CancellationToken.None);

    private MovieSeederJobService Job(DateOnly from) => new(_tmdb, NullLogger<MovieSeederJobService>.Instance, _blobs,
        JobSettings.Create(from), Repository<MovieEntity>(), Repository<Genre>(), Repository<ProducerCompany>(),
        Repository<Director>());

    private Task<List<MovieEntity>> SavedMoviesAsync() => Database.QueryAsync(db => db.Movies.AsNoTracking()
        .Include(m => m.MoviesGenres).ThenInclude(g => g.Genre)
        .Include(m => m.MoviesDirectors).ThenInclude(d => d.Director)
        .Include(m => m.MoviesProducerCompanies).ThenInclude(c => c.ProducerCompany)
        .OrderBy(m => m.Id)
        .ToListAsync());
}
