using Movie.Data;
using Movie.Data.Repositories;

namespace Movie.Tests.Support;

/// <summary>Base for tests that need the database but not the HTTP API. Starts every test with empty tables.</summary>
public abstract class DatabaseTest : IClassFixture<TestDatabase>, IAsyncLifetime
{
    protected DatabaseTest(TestDatabase database)
    {
        Database = database;
        Context = database.NewContext();
    }

    protected TestDatabase Database { get; }

    /// <summary>The context used by the code under test. Check results with Database.QueryAsync instead.</summary>
    protected MovieDbContext Context { get; }

    protected BaseRepository<T> Repository<T>() where T : class => new(Context);

    public virtual Task InitializeAsync() => Database.ResetAsync();

    public virtual async Task DisposeAsync() => await Context.DisposeAsync();
}
