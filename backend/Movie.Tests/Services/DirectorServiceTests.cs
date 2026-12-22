using Movie.Common.Exceptions;
using Movie.Data.Entities;
using Movie.Dto.Director;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class DirectorServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private DirectorService Service => new(Repository<Director>());

    [Fact]
    public async Task List_is_ordered_by_name_and_paged()
    {
        await Database.SeedAsync([.. Enumerable.Range(1, 22).Reverse().Select(i => TestData.Director($"Director {i:D2}"))]);

        DirectorCollectionDto first = await Service.GetAllDirectorsAsync(1);
        DirectorCollectionDto second = await Service.GetAllDirectorsAsync(2);

        Assert.Equal("Director 01", first.Directors.First().Name);
        Assert.Equal((20, 2), (first.Directors.Count, first.TotalPages));
        Assert.Equal(["Director 21", "Director 22"], second.Directors.Select(d => d.Name));
    }

    [Fact]
    public async Task Details_contain_only_the_directors_own_movies_best_first()
    {
        Director mann = TestData.Director("Mann");
        MovieEntity heat = DirectedBy(TestData.Movie("Heat"), mann);
        await Database.SeedAsync(
            DirectedBy(TestData.Movie("Ali"), mann), heat,
            DirectedBy(TestData.Movie("Jaws"), TestData.Director("Spielberg")),
            TestData.Rating(heat, TestData.User(), 9));

        DirectorWithMoviesDto details = await Service.GetDirectorDetailsWithMoviesAsync(mann.Id, 1, null);

        Assert.Equal("Mann", details.Name);
        Assert.Equal(["Heat", "Ali"], details.Movies.Select(m => m.Title));
        Assert.Equal((1, 1), (details.Page, details.TotalPages));
    }

    [Fact]
    public async Task Details_page_the_movies()
    {
        Director director = TestData.Director();
        await Database.SeedAsync([.. TestData.Movies(21).Select(m => DirectedBy(m, director))]);

        DirectorWithMoviesDto second = await Service.GetDirectorDetailsWithMoviesAsync(director.Id, 2, null);

        Assert.Equal((1, 2), (second.Movies.Count, second.TotalPages));
    }

    [Fact]
    public async Task Details_of_a_missing_director_throw()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.GetDirectorDetailsWithMoviesAsync(99, 1, null));

    private static MovieEntity DirectedBy(MovieEntity movie, Director director)
    {
        movie.MoviesDirectors.Add(new MoviesDirectors { Director = director });
        return movie;
    }
}
