using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Infrastructure
{
    internal static class TestDbFactory
    {
        public static CalorieDbContext CreateSqliteContext()
        {
            var connection = new SqliteConnection("Filename=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<CalorieDbContext>()
                .UseSqlite(connection)
                .Options;

            var context = new CalorieDbContext(options);
            // Same path as the app, so the tests also prove the migrations build a working schema.
            context.Database.Migrate();

            return context;
        }
    }
}
