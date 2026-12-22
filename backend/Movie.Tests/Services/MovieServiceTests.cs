using Microsoft.EntityFrameworkCore;
using Movie.Common.Exceptions;
using Movie.Data.Entities;
using Movie.Dto.Movies;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class MovieServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private MovieService Service => new(Repository<MovieEntity>());

    [Fact]
    public async Task Details_contain_everything_the_movie_page_shows()
    {
        MovieEntity movie = TestData.Movie("Heat");
        movie.BackDroopPoster = "backdrop.jpg";
        movie.MoviesGenres.Add(new MoviesGenres { Genre = TestData.Genre("Crime") });
        movie.MoviesDirectors.Add(new MoviesDirectors { Director = TestData.Director("Michael Mann") });
        movie.MoviesProducerCompanies.Add(new MoviesProducerCompanies { ProducerCompany = TestData.Company("Warner") });
        await Database.SeedAsync(movie,
            TestData.Rating(movie, TestData.User("a"), 7), TestData.Rating(movie, TestData.User("b"), 10));

        MovieDetailsResponseDto details = await Service.GetMovieDetailsAsync(movie.Id, null);

        Assert.Equal("Heat", details.Title);
        Assert.Equal("About Heat", details.Description);
        Assert.Equal("15-12-1995", details.ReleaseDate);
        Assert.Equal("Released", details.MovieStatus);
        Assert.Equal("backdrop.jpg", details.BackdropUrl);
        Assert.Equal(8.5, details.Rating);
        Assert.Equal("Crime", Assert.Single(details.Genres).Name);
        Assert.Equal("Michael Mann", Assert.Single(details.Directors).Name);
        Assert.Equal("Warner", Assert.Single(details.ProducerCompanies).Name);
    }

    [Fact]
    public async Task Details_of_a_movie_without_ratings_show_zero()
    {
        await Database.SeedAsync(TestData.Movie());

        Assert.Equal(0, (await Service.GetMovieDetailsAsync(1, null)).Rating);
    }

    [Fact]
    public async Task Opening_details_adds_one_view_to_that_movie_only()
    {
        await Database.SeedAsync(TestData.Movie("A", views: 5), TestData.Movie("B", views: 5));

        await Service.GetMovieDetailsAsync(1, null);

        Assert.Equal([6L, 5L], await Database.QueryAsync(db => db.Movies.OrderBy(m => m.Id).Select(m => m.Views).ToListAsync()));
    }

    [Fact]
    public async Task Views_are_not_lost_when_many_people_open_a_movie_together()
    {
        await Database.SeedAsync(TestData.Movie());

        await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var context = Database.NewContext();
            await new MovieService(new Movie.Data.Repositories.BaseRepository<MovieEntity>(context)).GetMovieDetailsAsync(1, null);
        }));

        Assert.Equal(10, await Database.QueryAsync(db => db.Movies.Select(m => m.Views).SingleAsync()));
    }

    [Fact]
    public async Task Details_of_a_missing_movie_throw()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.GetMovieDetailsAsync(99, null));

    [Fact]
    public async Task List_is_ordered_by_rating_then_views_then_title()
    {
        MovieEntity best = TestData.Movie("Best");
        await Database.SeedAsync(
            TestData.Movie("B unrated"), TestData.Movie("A unrated"), TestData.Movie("Popular", views: 50),
            TestData.Rating(best, TestData.User(), 9));

        MovieCollectionResponseDto list = await Service.GetMovieCollectionsAsync(1, null);

        Assert.Equal(["Best", "Popular", "A unrated", "B unrated"], list.Movies.Select(m => m.Title));
    }

    [Fact]
    public async Task List_is_split_into_pages_of_twenty_without_repeats()
    {
        await Database.SeedAsync([.. TestData.Movies(45)]);

        MovieCollectionResponseDto[] pages =
        [
            await Service.GetMovieCollectionsAsync(1, null),
            await Service.GetMovieCollectionsAsync(2, null),
            await Service.GetMovieCollectionsAsync(3, null),
            await Service.GetMovieCollectionsAsync(4, null)
        ];

        Assert.Equal([20, 20, 5, 0], pages.Select(p => p.Movies.Count));
        Assert.All(pages, p => Assert.Equal((3, 20), (p.TotalPages, p.MoviesPerPage)));
        Assert.Equal(45, pages.SelectMany(p => p.Movies).Select(m => m.Id).Distinct().Count());
    }

    [Fact]
    public async Task List_is_empty_when_there_are_no_movies()
    {
        MovieCollectionResponseDto list = await Service.GetMovieCollectionsAsync(1, null);

        Assert.Empty(list.Movies);
        Assert.Equal(0, list.TotalPages);
    }
}
