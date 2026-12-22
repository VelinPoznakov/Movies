using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Data.Repositories;
using Movie.Tests.Support;

namespace Movie.Tests.Data;

public class BaseRepositoryTests(TestDatabase database) : DatabaseTest(database)
{
    private BaseRepository<Genre> Genres => Repository<Genre>();

    [Fact]
    public async Task Create_saves_the_entity_and_fills_its_id()
    {
        Genre genre = TestData.Genre("Crime");

        Assert.True(await Genres.CreateEntityAsync(genre));

        Assert.True(genre.Id > 0);
        Assert.Equal("Crime", (await SavedGenresAsync()).Single().Name);
    }

    [Fact]
    public async Task Bulk_create_saves_all()
    {
        Assert.True(await Genres.BulkCreateEntitiesAsync([TestData.Genre("A"), TestData.Genre("B")]));

        Assert.Equal(["A", "B"], (await SavedGenresAsync()).Select(g => g.Name));
    }

    [Fact]
    public async Task Update_and_bulk_update_save_the_changes()
    {
        await Database.SeedAsync(TestData.Genre("A"), TestData.Genre("B"), TestData.Genre("C"));
        List<Genre> genres = await SavedGenresAsync();
        genres.ForEach(g => g.Name += "!");

        Assert.True(await Genres.UpdateEntityAsync(genres[0]));
        Assert.True(await Genres.BulkUpdateEntitiesAsync(genres.Skip(1).ToList()));

        Assert.Equal(["A!", "B!", "C!"], (await SavedGenresAsync()).Select(g => g.Name));
    }

    [Fact]
    public async Task Delete_and_bulk_delete_remove_only_the_given_entities()
    {
        await Database.SeedAsync(TestData.Genre("A"), TestData.Genre("B"), TestData.Genre("C"), TestData.Genre("D"));
        List<Genre> genres = await SavedGenresAsync();

        Assert.True(await Genres.DeleteEntityAsync(genres[0]));
        Assert.True(await Genres.BulkDeleteEntitiesAsync([genres[1], genres[2]]));

        Assert.Equal("D", (await SavedGenresAsync()).Single().Name);
    }

    [Fact]
    public async Task Get_by_id_finds_the_entity_or_returns_null()
    {
        await Database.SeedAsync(TestData.Genre("A"), TestData.Genre("B"));

        Assert.Equal("B", (await Genres.GetEntityByIdAsync<long, Genre>(2))!.Name);
        Assert.Null(await Genres.GetEntityByIdAsync<long, Genre>(99));
    }

    [Fact]
    public async Task Get_by_id_can_search_by_tmdb_id()
    {
        await Database.SeedAsync(TestData.Genre("A", tmdbId: 500), TestData.Genre("B", tmdbId: 1));

        Assert.Equal("A", (await Genres.GetEntityByIdAsync<long, Genre>(500, searchByTmdbId: true))!.Name);
    }

    [Fact]
    public async Task Get_by_id_tracks_only_when_asked()
    {
        await Database.SeedAsync(TestData.Genre());

        await Genres.GetEntityByIdAsync<long, Genre>(1);
        Assert.Empty(Context.ChangeTracker.Entries());

        await Genres.GetEntityByIdAsync<long, Genre>(1, asNoTracking: false);
        Assert.Single(Context.ChangeTracker.Entries());

        Genres.ClearTracking();
        Assert.Empty(Context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Get_all_filters_projects_orders_and_pages()
    {
        await Database.SeedAsync(
            TestData.Movie("Old", views: 1), TestData.Movie("B", views: 5), TestData.Movie("A", views: 5),
            TestData.Movie("Top", views: 9), TestData.Movie("Hidden", views: 100));

        List<string> titles = await Repository<MovieEntity>().GetAllAsync(
            filter: m => m.Title != "Hidden",
            orders: new Dictionary<Expression<Func<MovieEntity, object>>, bool>
            {
                [m => m.Views] = false,
                [m => m.Title] = true
            },
            projection: m => m.Title,
            skip: 1,
            take: 2);

        Assert.Equal(["A", "B"], titles);
    }

    [Fact]
    public async Task Get_all_can_include_related_data()
    {
        MovieEntity movie = TestData.Movie();
        AppUser user = TestData.User();
        await Database.SeedAsync(TestData.Rating(movie, user, 8));

        MovieEntity loaded = (await Repository<MovieEntity>()
            .GetAllAsync<MovieEntity>(include: q => q.Include(m => m.Ratings))).Single();

        Assert.Equal(8, loaded.Ratings.Single().Value);
    }

    [Fact]
    public async Task Count_and_exists_use_the_filter()
    {
        await Database.SeedAsync(TestData.Genre("A", 10), TestData.Genre("B", 20));

        Assert.Equal(2, await Genres.CountAsync());
        Assert.Equal(1, await Genres.CountAsync(g => g.Name == "A"));
        Assert.True(await Genres.DoesEntityExistAsync(g => g.Name == "B"));
        Assert.False(await Genres.DoesEntityExistAsync(g => g.Name == "C"));
        Assert.True(await Genres.DoesEntityExistByTmdbIdAsync(20));
        Assert.False(await Genres.DoesEntityExistByTmdbIdAsync(30));
    }

    [Fact]
    public async Task Update_property_changes_only_the_matching_rows()
    {
        await Database.SeedAsync(TestData.Genre("A"), TestData.Genre("B"));

        await Genres.UpdateEntityPropertyAsync(g => g.Name == "A", s => s.SetProperty(g => g.Name, "Changed"));

        Assert.Equal(["B", "Changed"], (await SavedGenresAsync()).Select(g => g.Name).Order());
    }

    [Fact]
    public async Task Update_property_says_whether_anything_was_updated()
    {
        await Database.SeedAsync(TestData.Genre("A"));

        Assert.True(await Genres.UpdateEntityPropertyAsync(g => g.Name == "A", s => s.SetProperty(g => g.Name, "B")));
        Assert.False(await Genres.UpdateEntityPropertyAsync(g => g.Name == "Missing", s => s.SetProperty(g => g.Name, "B")));
    }

    private Task<List<Genre>> SavedGenresAsync()
        => Database.QueryAsync(db => db.Genres.AsNoTracking().OrderBy(g => g.Id).ToListAsync());
}
