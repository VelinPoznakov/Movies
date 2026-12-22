using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Movie.Dto.TMDB.Movie;
using Movie.Infrastructure.ExternalSystems;

namespace Movie.Tests.ExternalSystems;

public class TmdbHandlerTests
{
    private readonly StubHttp _api = new("https://tmdb.test/3/");
    private readonly StubHttp _images = new("https://images.test/t/p/");

    [Fact]
    public async Task Discover_sends_the_configured_filters_and_reads_the_page()
    {
        _api.Reply("""{"page":2,"total_pages":7,"results":[{"id":949,"title":"Heat","release_date":"1995-12-15"}]}""");

        MovieCollectionResponseDto page = (await Handler().DiscoverMoviesAsync(new(1995, 1, 1), new(1995, 12, 31), 2))!;

        Assert.Equal(7, page.TotalPages);
        Assert.Equal((949, "Heat"), (page.Movies.Single().TmdbId, page.Movies.Single().Title));
        Uri url = _api.Requests.Single();
        Assert.Equal("/3/discover/movie", url.AbsolutePath);
        foreach (string part in new[] { "page=2", "language=en-US", "include_adult=false", "vote_count.gte=50",
                     "primary_release_date.gte=1995-01-01", "primary_release_date.lte=1995-12-31" })
            Assert.Contains(part, url.Query);
    }

    [Fact]
    public async Task Discover_returns_null_when_there_are_no_movies()
    {
        _api.Reply("""{"page":1,"total_pages":0,"results":[]}""");

        Assert.Null(await Handler().DiscoverMoviesAsync(new(1995, 1, 1), new(1995, 12, 31)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Details_ask_for_the_crew_only_when_needed(bool includeCast)
    {
        _api.Reply("""{"id":949,"runtime":170,"genres":[{"id":80,"name":"Crime"}],"credits":{"crew":[{"id":1,"name":"Mann","job":"Director"}]}}""");

        MovieDetailsResponseDto details = (await Handler().GetMovieDetailsAsync(949, includeCast))!;

        Assert.Equal((170, "Crime", "Director"),
            (details.Runtime, details.GenreResponseDtos.Single().Name, details.CreditsDto.Crew.Single().Job));
        Assert.Equal("/3/movie/949", _api.Requests.Single().AbsolutePath);
        Assert.Equal(includeCast, _api.Requests.Single().Query.Contains("append_to_response=credits"));
    }

    [Fact]
    public async Task Person_and_company_use_their_own_addresses()
    {
        _api.Reply("""{"id":1,"profile_path":"/p.jpg","logo_path":"/l.png"}""");

        Assert.Equal("/p.jpg", (await Handler().GetPersonAsync(1))!.ProfilePath);
        Assert.Equal("/l.png", (await Handler().GetCompanyAsync(2))!.LogoPath);
        Assert.Equal(["/3/person/1", "/3/company/2"], _api.Requests.Select(r => r.AbsolutePath));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Errors_from_tmdb_give_null(HttpStatusCode status)
    {
        _api.Reply("{}", status);
        _images.Reply("", status);

        Assert.Null(await Handler().GetMovieDetailsAsync(1));
        Assert.Null(await Handler().GetImageStreamAsync("w500/x.jpg"));
    }

    [Fact]
    public async Task Image_is_downloaded_from_the_image_server()
    {
        _images.Reply("image bytes");

        await using Stream image = (await Handler().GetImageStreamAsync("w500/x.jpg"))!;

        Assert.Equal("image bytes", await new StreamReader(image).ReadToEndAsync());
        Assert.Equal("https://images.test/t/p/w500/x.jpg", _images.Requests.Single().ToString());
    }

    private TMDBHandler Handler()
    {
        Mock<IHttpClientFactory> clients = new();
        clients.Setup(c => c.CreateClient("TMDB")).Returns(() => _api.Client());
        clients.Setup(c => c.CreateClient("TMDBImages")).Returns(() => _images.Client());

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TMDBSettings:Endpoints:DiscoverMovies"] = "discover/movie",
            ["TMDBSettings:Endpoints:MovieDetails"] = "movie/{0}",
            ["TMDBSettings:Endpoints:Person"] = "person/{0}",
            ["TMDBSettings:Endpoints:Company"] = "company/{0}",
            ["TMDBSettings:Query:Language"] = "en-US",
            ["TMDBSettings:Query:IncludeAdult"] = "false",
            ["TMDBSettings:Query:MinVoteCount"] = "50",
            ["TMDBSettings:Query:MinRuntime"] = "20",
            ["TMDBSettings:Query:AppendToResponse"] = "credits"
        }).Build();

        return new TMDBHandler(NullLogger<TMDBHandler>.Instance, clients.Object, configuration);
    }

    private sealed class StubHttp(string baseAddress) : HttpMessageHandler
    {
        private string _body = "{}";
        private HttpStatusCode _status = HttpStatusCode.OK;

        public List<Uri> Requests { get; } = new();

        public void Reply(string body, HttpStatusCode status = HttpStatusCode.OK) => (_body, _status) = (body, status);

        public HttpClient Client() => new(this, disposeHandler: false) { BaseAddress = new Uri(baseAddress) };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            });
        }
    }
}
