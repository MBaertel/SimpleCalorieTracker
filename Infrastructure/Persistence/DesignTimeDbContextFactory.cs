using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence
{
    /// <summary>
    /// Lets the EF tools build the context when adding migrations (the app itself is a MAUI project they cannot start).
    /// Run from the repository root: <c>dotnet ef migrations add &lt;Name&gt; --project Infrastructure</c>.
    /// </summary>
    internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CalorieDbContext>
    {
        public CalorieDbContext CreateDbContext(string[] args) =>
            new(new DbContextOptionsBuilder<CalorieDbContext>()
                .UseSqlite("Data Source=design-time.db3")
                .Options);
    }
}
