using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests.Infrastructure
{
    /// <summary>The app keeps its data in a SQLite file whose schema is built and upgraded by migrations.</summary>
    [TestClass]
    public class MigrationTests
    {
        [TestMethod]
        public void Migrations_match_the_model()
        {
            using var ctx = TestDbFactory.CreateSqliteContext();

            // Fails when the model changed without a migration: run 'dotnet ef migrations add <Name> --project Infrastructure'.
            Assert.IsFalse(ctx.Database.HasPendingModelChanges());
        }

        [TestMethod]
        public void File_database_is_created_on_first_start_and_reused_on_the_next()
        {
            var path = Path.Combine(Path.GetTempPath(), $"calorietracker-test-{Guid.NewGuid():N}.db3");
            var options = new DbContextOptionsBuilder<CalorieDbContext>()
                .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path }.ToString())
                .Options;
            try
            {
                using (var first = new CalorieDbContext(options))
                {
                    first.Database.Migrate();
                    first.Goals.Add(new GoalsEntity { CaloriesPerDay = 2100m, ProteinGrams = 140m });
                    first.SaveChanges();
                }

                Assert.IsTrue(File.Exists(path));

                using var second = new CalorieDbContext(options);
                second.Database.Migrate(); // Nothing to apply, and the data is still there.
                Assert.AreEqual(0, second.Database.GetPendingMigrations().Count());
                Assert.AreEqual(2100m, second.Goals.Single().CaloriesPerDay);
                Assert.IsTrue(second.ExerciseLibrary.Any(), "Built-in exercises are seeded by the migration.");
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                File.Delete(path);
            }
        }
    }
}
