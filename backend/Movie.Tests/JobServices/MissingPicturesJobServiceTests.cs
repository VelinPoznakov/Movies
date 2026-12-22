using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Movie.Data.Entities;
using Movie.JobServices.JobServices;
using Movie.Tests.Support;

namespace Movie.Tests.JobServices;

public class MissingPicturesJobServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private readonly FakeTmdb _tmdb = new();
    private readonly FakeBlobHandler _blobs = new();

    [Fact]
    public async Task Fills_every_kind_of_missing_picture()
    {
        await Database.SeedAsync(TestData.Movie("Heat", tmdbId: 1), TestData.Director("Mann", 2), TestData.Company("Warner", 3));
        _tmdb.AddMovie(1, m => (m.PosterPath, m.BackdropPath) = ("/p.jpg", "/b.jpg"));
        _tmdb.PersonImages[2] = "/d.jpg";
        _tmdb.CompanyImages[3] = "/c.png";

        await RunAsync();

        MovieEntity movie = await MovieAsync();
        Assert.StartsWith("https://blobs.test/posters/", movie.PosterBlobName);
        Assert.StartsWith("https://blobs.test/backdrops/", movie.BackDroopPoster);
        Assert.StartsWith("https://blobs.test/directors/", await Database.QueryAsync(db => db.Directors.Select(d => d.ProfilePath).SingleAsync()));
        Assert.StartsWith("https://blobs.test/companies/", await Database.QueryAsync(db => db.ProducerCompanies.Select(c => c.LogoPath).SingleAsync()));
    }

    [Fact]
    public async Task Leaves_existing_pictures_alone()
    {
        MovieEntity movie = TestData.Movie(tmdbId: 1);
        movie.PosterBlobName = "mine.jpg";
        await Database.SeedAsync(movie);
        _tmdb.AddMovie(1, m => (m.PosterPath, m.BackdropPath) = ("/p.jpg", "/b.jpg"));

        await RunAsync();

        Assert.Equal("mine.jpg", (await MovieAsync()).PosterBlobName);
        Assert.Equal("backdrops", Assert.Single(_blobs.Uploads).Container);
    }

    [Fact]
    public async Task Skips_what_tmdb_cannot_give_and_still_saves_the_rest()
    {
        await Database.SeedAsync(
            TestData.Director("No TMDB id"), TestData.Director("No image", 1),
            TestData.Director("Unknown", 2), TestData.Director("Broken image", 3), TestData.Director("Good", 4));
        _tmdb.PersonImages[1] = null;
        _tmdb.PersonImages[3] = "/broken.jpg";
        _tmdb.MissingImages.Add("w185/broken.jpg");
        _tmdb.PersonImages[4] = "/good.jpg";

        await RunAsync();

        Assert.Equal(["Good"], await Database.QueryAsync(db =>
            db.Directors.Where(d => d.ProfilePath != null).Select(d => d.Name).ToListAsync()));
    }

    [Fact]
    public async Task An_upload_error_does_not_stop_the_job()
    {
        await Database.SeedAsync(TestData.Director("Mann", 2));
        _tmdb.PersonImages[2] = "/d.jpg";
        _blobs.UploadError = new InvalidOperationException("storage is down");

        await RunAsync();

        Assert.Null(await Database.QueryAsync(db => db.Directors.Select(d => d.ProfilePath).SingleAsync()));
    }

    private Task RunAsync() => new MissingPicturesJobService(Repository<MovieEntity>(), Repository<Director>(),
        Repository<ProducerCompany>(), _tmdb, JobSettings.Create(DateOnly.MinValue),
        NullLogger<MissingPicturesJobService>.Instance, _blobs).ExecuteAsync(CancellationToken.None);

    private Task<MovieEntity> MovieAsync() => Database.QueryAsync(db => db.Movies.AsNoTracking().SingleAsync());
}
