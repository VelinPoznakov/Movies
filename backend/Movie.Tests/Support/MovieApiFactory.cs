using System.Net;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Moq;
using Movie.Infrastructure.ExternalSystems.Contracts;

namespace Movie.Tests.Support;

/// <summary>
/// Starts the real application (Program.cs) in memory, with a test database and fake external systems.
/// The environment is "Testing", so appsettings.Development.json and its real connection strings are never read.
/// </summary>
public class MovieApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@example.com";
    public const string Password = "Str0ng!Password";
    public const string ClientIp = "203.0.113.7";

    public TestDatabase Database { get; } = new();
    public FakeBlobHandler Blobs { get; } = new();
    public FakeTmdb Tmdb { get; } = new();

    protected virtual Dictionary<string, string> ExtraSettings => new();

    public Task InitializeAsync() => Database.InitializeAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        Dictionary<string, string> settings = new()
        {
            // UseSetting, because Program.cs reads these before the host is built.
            ["ConnectionStrings:DefaultConnection"] = Database.ConnectionString,
            ["ConnectionStrings:AzureBlobStorage"] = "UseDevelopmentStorage=true",
            ["JWT:SigningKey"] = "test-signing-key-that-is-longer-than-32-bytes",
            ["JWT:Issuer"] = "movie-tests",
            ["JWT:Audience"] = "movie-tests",
            ["TMDBSettings:Host"] = "https://tmdb.test/",
            ["TMDBSettings:ImageHost"] = "https://images.test/",
            ["TMDBSettings:AccessToken"] = "not-a-real-token",
            ["BlobStorage:Containers:UserProfile"] = "user-profile",
            ["JobServices:MovieSeederJobService:Enabled"] = "false",
            ["JobServices:MovieSeederJobService:CronPattern"] = "0 3 * * *",
            ["JobServices:MissingPicturesJobService:Enabled"] = "false",
            ["JobServices:MissingPicturesJobService:CronPattern"] = "0 3 * * *",
            ["SeedRoles"] = "true",
            ["SeedAdminUser"] = "true",
            ["AdminUser:Username"] = "admin",
            ["AdminUser:Email"] = AdminEmail,
            ["AdminUser:Password"] = Password,
            ["Identity:Lockout:MaxFailedAccessAttempts"] = "3"
        };

        foreach ((string key, string value) in settings.Concat(ExtraSettings))
            builder.UseSetting(key, value);

        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<BlobServiceClient>();
            services.AddSingleton(FakeBlobServiceClient());
            services.RemoveAll<IBlobHandler>();
            services.AddSingleton<IBlobHandler>(Blobs);
            services.RemoveAll<ITMDBHandler>();
            services.AddSingleton<ITMDBHandler>(Tmdb);
            services.AddSingleton<IStartupFilter, ClientIpStartupFilter>();
        });
    }

    // The app creates its containers at startup; this accepts those calls without a server.
    private static BlobServiceClient FakeBlobServiceClient()
    {
        Mock<BlobServiceClient> client = new();
        client.Setup(c => c.GetBlobContainerClient(It.IsAny<string>())).Returns(Mock.Of<BlobContainerClient>());
        return client.Object;
    }

    // The in-memory server has no network connection, so requests would have no IP address.
    private sealed class ClientIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(ClientIp);
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
