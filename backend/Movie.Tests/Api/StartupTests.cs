using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Movie.Data;
using Movie.Data.Repositories.Interfaces;
using Movie.Data.Seed;
using Movie.JobServices;
using Movie.JobServices.Contracts;
using Movie.Services.Interfaces;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

/// <summary>Services, jobs and filters are found by scanning, so a mistake shows up only when the app starts.</summary>
public class StartupTests(MovieApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Tests_never_use_a_real_database()
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        string used = scope.ServiceProvider.GetRequiredService<MovieDbContext>().Database.GetConnectionString()!;

        Assert.StartsWith("test_", new Npgsql.NpgsqlConnectionStringBuilder(used).Database);
    }

    [Fact]
    public async Task Every_service_interface_can_be_created()
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        List<Type> interfaces = typeof(IMovieService).Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Namespace == typeof(IMovieService).Namespace).ToList();

        Assert.NotEmpty(interfaces);
        Assert.All(interfaces, type => Assert.NotNull(scope.ServiceProvider.GetRequiredService(type)));
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IBaseRepository<Movie.Data.Entities.Genre>>());
    }

    [Fact]
    public void Every_job_is_scheduled_once_and_can_be_created()
    {
        IEnumerable<Type> jobs = typeof(IScheduleTask).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsAssignableTo(typeof(IScheduleTask)));

        IEnumerable<Type> scheduled = Factory.Services.GetServices<IHostedService>().Select(s => s.GetType())
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ScheduleTask<>))
            .Select(t => t.GetGenericArguments()[0]);

        Assert.Equal(jobs.OrderBy(t => t.Name), scheduled.OrderBy(t => t.Name));

        using IServiceScope scope = Factory.Services.CreateScope();
        Assert.All(jobs, job => Assert.NotNull(scope.ServiceProvider.GetRequiredService(job)));
    }

    [Fact]
    public void Tracking_filter_runs_on_every_endpoint()
        => Assert.Contains(Factory.Services.GetRequiredService<IOptions<MvcOptions>>().Value.Filters,
            f => f is TypeFilterAttribute { ImplementationType.Name: "RequestTrackingFilter" });

    [Fact]
    public async Task Seeding_creates_roles_and_one_admin_even_when_run_twice()
    {
        await Database.QueryAsync(db => db.Roles.ExecuteDeleteAsync());

        for (int i = 0; i < 2; i++)
            await WithServiceAsync<IIdentitySeeder, bool>(async seeder =>
            {
                await seeder.SeedRolesAsync();
                await seeder.SeedAdminUserAsync();
                return true;
            });

        Assert.Equal(["Admin", "User"], await Database.QueryAsync(db => db.Roles.Select(r => r.Name).OrderBy(n => n).ToListAsync()));
        Assert.Equal(MovieApiFactory.AdminEmail, await Database.QueryAsync(db => db.Users.Select(u => u.Email).SingleAsync()));
        Assert.Equal("Admin", await Database.QueryAsync(db => db.UserRoles
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name).SingleAsync()));
    }
}
