using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Movie.Data;
using Movie.Entities;

namespace Movie.Infrastructure;

public static class ApplicationConfiguration
{
    public static void WebApplicationConfiguration(WebApplicationBuilder builder)
    {
        string dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                                    ?? throw new ArgumentException("Database connection string missing");
            
        builder.Services.AddDbContext<MovieDbContext>(options =>
            options.UseNpgsql(dbConnectionString));

        builder.Services
            .AddIdentityCore<AppUser>(options => options.AddIdentityConfiguration(builder.Configuration))
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<MovieDbContext>();
            
        builder
            .Services
            .AddAuthentication(options => options.AddShemaConfiguration())
            .AddJwtBearer(options => options.AddJWTBearerOptions(builder.Configuration));

        builder.Services.AddServices();
        builder.Services.StartupSeeders();
        builder.Services.AddRepositories();
        builder.Services.AddBackgroundServices();
            
        builder.Services.AddAzureBlobStorage(builder.Configuration);
            
        string[] cors = builder
            .Configuration
            .GetSection("Cors")
            .ToString()?
            .Split(", ") ?? throw new ArgumentException("Cors configuration missing");

        builder.Services.AddCors(options => options.AddCorsOptions(cors));
            
        builder.Services.AddExternalSystemServices(builder.Configuration);
            
        builder.Services.AddControllers(options => options.AddFilters());

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.AddSwaggerGenOptions(builder.Configuration));
    }
    
    public static async Task WebApplicationConfigurationAsync(WebApplication app)
    {
        await app.EnsureBlobContainersExistsAsync(app.Configuration);

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options => options.AddSwaggerUIOptions(app.Environment, app.Configuration));
        }

        app.RoleSeeder(app.Configuration);
        app.AdminUserSeeder(app.Configuration);
            
        app.UseCors(CorsPolicies.CORSPOLICYNAME);

        app.UseHttpsRedirection();

        app.UseAuthentication();

        app.UseAuthorization();

        app.MapControllers();
            
        app.Run();
    }
}