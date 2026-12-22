using Movie.Common.Exceptions;
using Movie.Data.Entities;
using Movie.Dto.Genre;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class GenreServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private GenreService Service => new(Repository<Genre>());

    [Fact]
    public async Task List_returns_genres_with_paging()
    {
        await Database.SeedAsync([.. Enumerable.Range(1, 21).Select(i => TestData.Genre($"Genre {i}"))]);

        GenreCollectionDto first = await Service.GetAllGenresAsync(1);
        GenreCollectionDto second = await Service.GetAllGenresAsync(2);

        Assert.Equal((20, 1, 2), (first.Genres.Count, first.Page, first.TotalPages));
        Assert.Single(second.Genres);
    }

    [Fact]
    public async Task Details_contain_only_the_movies_of_that_genre_best_first()
    {
        Genre crime = TestData.Genre("Crime");
        MovieEntity good = InGenre(TestData.Movie("Good"), crime);
        await Database.SeedAsync(
            InGenre(TestData.Movie("Unrated"), crime), InGenre(TestData.Movie("Popular", views: 9), crime), good,
            InGenre(TestData.Movie("Other"), TestData.Genre("Comedy")),
            TestData.Rating(good, TestData.User(), 8));

        GenreWithMoviesDto details = await Service.GetGenreDetailsWithMoviesAsync(crime.Id, 1, null);

        Assert.Equal("Crime", details.Name);
        Assert.Equal(["Good", "Popular", "Unrated"], details.Movies.Select(m => m.Title));
        Assert.Equal(8, details.Movies.First().Rating);
    }

    [Fact]
    public async Task Details_page_the_movies()
    {
        Genre genre = TestData.Genre();
        await Database.SeedAsync([.. TestData.Movies(25).Select(m => InGenre(m, genre))]);

        GenreWithMoviesDto second = await Service.GetGenreDetailsWithMoviesAsync(genre.Id, 2, null);

        Assert.Equal((5, 2, 2), (second.Movies.Count, second.Page, second.TotalPages));
    }

    [Fact]
    public async Task Details_of_a_genre_without_movies_are_empty()
    {
        await Database.SeedAsync(TestData.Genre());

        GenreWithMoviesDto details = await Service.GetGenreDetailsWithMoviesAsync(1, 1, null);

        Assert.Empty(details.Movies);
        Assert.Equal(0, details.TotalPages);
    }

    [Fact]
    public async Task Details_of_a_missing_genre_throw()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.GetGenreDetailsWithMoviesAsync(99, 1, null));

    private static MovieEntity InGenre(MovieEntity movie, Genre genre)
    {
        movie.MoviesGenres.Add(new MoviesGenres { Genre = genre });
        return movie;
    }
}
