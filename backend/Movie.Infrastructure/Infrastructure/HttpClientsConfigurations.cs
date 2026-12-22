using System.Net.Http.Headers;
using Movie.Infrastructure.ExternalSystems;
using Movie.Infrastructure.ExternalSystems.Contracts;

namespace Movie.Infrastructure.Infrastructure;

public static class HttpClientsConfigurations
{
    public static void AddExternalSystemServices(this IServiceCollection services, IConfiguration config)
    {
        IConfigurationSection section = config.GetSection("TMDBSettings");

        services.AddHttpClient("TMDB", client =>
        {
            client.BaseAddress =
                new Uri($"{section.GetValue<string>("Host")}{section.GetValue<string>("HostVersion")}/");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", section.GetValue<string>("AccessToken"));

            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddHttpClient("TMDBImages", client =>
        {
            client.BaseAddress = new Uri(section.GetValue<string>("ImageHost")!);
        });

        services.AddScoped<ITMDBHandler, TMDBHandler>();
    }
}
