using Movie.Tests.Support;

namespace Movie.Tests.Api;

public class CorsTests(CorsTests.CorsFactory factory) : IClassFixture<CorsTests.CorsFactory>
{
    private const string Frontend = "http://localhost:5173";

    public sealed class CorsFactory : MovieApiFactory
    {
        protected override Dictionary<string, string> ExtraSettings => new() { ["Cors:0"] = Frontend };
    }

    [KnownBugFact("The Cors setting is never read: GetSection(\"Cors\").ToString() returns the class name, so every other address is blocked.")]
    public async Task Configured_address_is_allowed() => Assert.Equal(Frontend, await AllowedOriginAsync(Frontend));

    [Fact]
    public async Task Other_addresses_are_not_allowed() => Assert.Null(await AllowedOriginAsync("https://evil.example"));

    private async Task<string?> AllowedOriginAsync(string origin)
    {
        HttpRequestMessage request = new(HttpMethod.Get, "/api/Genre/all");
        request.Headers.Add("Origin", origin);

        HttpResponseMessage response = await factory.CreateClient().SendAsync(request);

        return response.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
            ? values.Single()
            : null;
    }
}
