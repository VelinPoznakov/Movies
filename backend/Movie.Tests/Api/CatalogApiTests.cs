using System.Net;
using System.Net.Http.Json;
using Movie.Data.Entities;
using Movie.Dto.Director;
using Movie.Dto.Genre;
using Movie.Dto.Movies;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

/// <summary>Movies, genres and directors: everything a visitor can browse.</summary>
public class CatalogApiTests(MovieApiFactory factory) : ApiTest(factory)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        MovieEntity movie = TestData.Movie("Heat");
        movie.MoviesGenres.Add(new MoviesGenres { Genre = TestData.Genre("Crime") });
        movie.MoviesDirectors.Add(new MoviesDirectors { Director = TestData.Director("Mann") });
        await Database.SeedAsync(TestData.Comment(movie, TestData.User(), "Great movie!"));
    }

    [Fact]
    public async Task Visitors_can_browse_everything()
    {
        MovieDetailsResponseDto movie = (await Client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!;
        Assert.Equal("Heat", movie.Title);
        Assert.Equal("Great movie!", Assert.Single(movie.Comments.Comments).Content);

        Assert.Single((await Client.GetFromJsonAsync<MovieCollectionResponseDto>("/api/Movies/all"))!.Movies);
        Assert.Equal("Crime", Assert.Single((await Client.GetFromJsonAsync<GenreCollectionDto>("/api/Genre/all"))!.Genres).Name);
        Assert.Equal("Heat", Assert.Single((await Client.GetFromJsonAsync<GenreWithMoviesDto>("/api/Genre/1"))!.Movies).Title);
        Assert.Equal("Mann", Assert.Single((await Client.GetFromJsonAsync<DirectorCollectionDto>("/api/Director/all"))!.Directors).Name);
        Assert.Equal("Heat", Assert.Single((await Client.GetFromJsonAsync<DirectorWithMoviesDto>("/api/Director/1"))!.Movies).Title);
    }

    [Theory]
    [InlineData("/api/Movies/99")]
    [InlineData("/api/Genre/99")]
    [InlineData("/api/Director/99")]
    [InlineData("/api/Movies/abc")]
    [InlineData("/api/Unknown")]
    public async Task Things_that_do_not_exist_are_not_found(string url)
        => Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(url)).StatusCode);

    [Theory]
    [InlineData("/api/Movies/all?page=2")]
    [InlineData("/api/Genre/all?page=2")]
    [InlineData("/api/Genre/1?page=2")]
    [InlineData("/api/Director/all?page=2")]
    [InlineData("/api/Director/1?moviesPage=2")]
    [InlineData("/api/Comment/1/all?page=2")]
    [InlineData("/api/Movies/all?page=0")]
    [InlineData("/api/Movies/all?page=-5")]
    [InlineData("/api/Genre/1?page=0")]
    [InlineData("/api/Genre/1?page=-5")]
    [InlineData("/api/Director/1?moviesPage=0")]
    [InlineData("/api/Director/1?moviesPage=-5")]
    [InlineData("/api/Comment/1/all?page=0")]
    public async Task Page_outside_the_list_is_not_an_error(string url)
        => Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(url)).StatusCode);

    [Theory]
    [InlineData("/api/Movies/all?page=abc")]
    [InlineData("/api/Movies/all?page=99999999999")]
    public async Task Page_that_is_not_a_number_is_a_bad_request(string url)
        => Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync(url)).StatusCode);
}
