using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Movie.Data;
using Movie.Data.Entities.Enums;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Movie.Tests.Support;

/// <summary>
/// One PostgreSQL container is shared by the whole run. Every test class gets its own database,
/// copied from a migrated template, so classes can run in parallel without seeing each other's data.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    private const string TemplateName = "movies_template";

    private static readonly Lazy<Task<PostgreSqlContainer>> Server = new(StartServerAsync);
    private static readonly SemaphoreSlim CreateLock = new(1, 1);

    public string ConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        PostgreSqlContainer server = await Server.Value;
        string name = $"test_{Guid.NewGuid():N}";

        await CreateLock.WaitAsync();
        try
        {
            await ExecuteAsync(For(server, "postgres", pooling: false),
                $"CREATE DATABASE {name} TEMPLATE {TemplateName}");
        }
        finally
        {
            CreateLock.Release();
        }

        ConnectionString = For(server, name, pooling: true);
    }

    public async Task DisposeAsync()
    {
        PostgreSqlContainer server = await Server.Value;
        string name = new NpgsqlConnectionStringBuilder(ConnectionString).Database!;

        await ExecuteAsync(For(server, "postgres", pooling: false), $"DROP DATABASE {name} WITH (FORCE)");
    }

    public MovieDbContext NewContext()
        => new(new DbContextOptionsBuilder<MovieDbContext>().UseNpgsql(ConnectionString).Options);

    /// <summary>Empties every table except the roles, and restarts the id counters.</summary>
    public Task ResetAsync() => ExecuteAsync(ConnectionString, """
        DO $$
        DECLARE names text;
        BEGIN
            SELECT string_agg(format('%I', tablename), ', ') INTO names
            FROM pg_tables
            WHERE schemaname = 'public' AND tablename NOT IN ('__EFMigrationsHistory', 'AspNetRoles');
            EXECUTE 'TRUNCATE ' || names || ' RESTART IDENTITY CASCADE';
        END $$;
        """);

    public async Task SeedAsync(params object[] entities)
    {
        await using MovieDbContext context = NewContext();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    public async Task<TResult> QueryAsync<TResult>(Func<MovieDbContext, Task<TResult>> query)
    {
        await using MovieDbContext context = NewContext();
        return await query(context);
    }

    private static async Task<PostgreSqlContainer> StartServerAsync()
    {
        PostgreSqlContainer server = new PostgreSqlBuilder("postgres:latest")
            .WithDatabase(TemplateName)
            .WithCommand("-c", "max_connections=500", "-c", "fsync=off", "-c", "full_page_writes=off")
            .Build();

        await server.StartAsync();

        await using MovieDbContext context = new(new DbContextOptionsBuilder<MovieDbContext>()
            .UseNpgsql(For(server, TemplateName, pooling: false))
            // A missing migration is reported by DatabaseModelTests instead of failing every test.
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options);

        await context.Database.MigrateAsync();

        context.Roles.AddRange(Enum.GetNames<UserRole>().Select(role => new IdentityRole<Guid>(role)
        {
            Id = Guid.NewGuid(),
            NormalizedName = role.ToUpperInvariant()
        }));
        await context.SaveChangesAsync();

        return server;
    }

    private static string For(PostgreSqlContainer server, string database, bool pooling)
        => new NpgsqlConnectionStringBuilder(server.GetConnectionString())
        {
            Database = database,
            Pooling = pooling,
            MaxPoolSize = 20
        }.ConnectionString;

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using NpgsqlConnection connection = new(connectionString);
        await connection.OpenAsync();
        await using NpgsqlCommand command = new(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
