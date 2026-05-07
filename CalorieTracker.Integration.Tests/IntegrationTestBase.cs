using CalorieTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests;

/// <summary>
/// Base for all integration tests. Spins up a fresh SQLite temp-file database before each
/// test and tears it down afterwards. Subclasses access the context via <see cref="Db"/>.
/// </summary>
public abstract class IntegrationTestBase
{
    private string _dbPath = null!;

    protected CalorieDbContext Db { get; private set; } = null!;

    [SetUp]
    public virtual async Task SetUpAsync()
    {
        _dbPath = Path.GetTempFileName();

        var options = new DbContextOptionsBuilder<CalorieDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        Db = new CalorieDbContext(options);
        await Db.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public virtual async Task TearDownAsync()
    {
        await Db.DisposeAsync();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }
}