using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Dto.Auth;
using Movie.Dto.Token;

namespace Movie.Tests.Support;

public sealed record SignedInUser(HttpClient Client, Guid Id, string Username, string AccessToken);

/// <summary>Base for tests that send real HTTP requests to the application.</summary>
public abstract class ApiTest : IClassFixture<MovieApiFactory>, IAsyncLifetime
{
    protected ApiTest(MovieApiFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected MovieApiFactory Factory { get; }
    protected TestDatabase Database => Factory.Database;

    /// <summary>A visitor who is not signed in.</summary>
    protected HttpClient Client { get; }

    public virtual async Task InitializeAsync()
    {
        await Database.ResetAsync();
        Factory.Blobs.Reset();
    }

    public virtual Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Registers through the API and returns a client that sends the access token.</summary>
    protected async Task<SignedInUser> SignInAsync(string username = "ivan")
    {
        HttpClient client = Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/Account/register", new RegisterDto
        {
            Username = username,
            Email = $"{username}@example.com",
            Password = MovieApiFactory.Password
        });
        response.EnsureSuccessStatusCode();

        TokenDto token = (await response.Content.ReadFromJsonAsync<TokenDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        Guid id = await Database.QueryAsync(db => db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync());

        return new SignedInUser(client, id, username, token.Token);
    }

    /// <summary>The log is saved after the response is sent, so wait for it.</summary>
    protected async Task<RequestLog?> FindLogAsync(string path, int timeoutMs = 5000)
    {
        DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (true)
        {
            RequestLog? log = await Database.QueryAsync(db => db.RequestLogs
                .Where(l => l.Path == path)
                .OrderByDescending(l => l.StartedAt)
                .FirstOrDefaultAsync());

            if (log != null || DateTime.UtcNow > end)
                return log;

            await Task.Delay(25);
        }
    }

    /// <summary>Runs code against the application's own services.</summary>
    protected async Task<TResult> WithServiceAsync<TService, TResult>(Func<TService, Task<TResult>> action)
        where TService : notnull
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }
}
