using Movie.Infrastructure;

namespace Movie
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            ApplicationConfiguration.WebApplicationConfiguration(builder);

            WebApplication app = builder.Build();

            await ApplicationConfiguration.WebApplicationConfigurationAsync(app);
        }
    }
}
