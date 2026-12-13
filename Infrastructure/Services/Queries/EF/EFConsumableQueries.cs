using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFConsumableQueries : IConsumableQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFConsumableQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<ConsumableSummary>> Search(string name, StringComparisonType comparison = StringComparisonType.StartsWith,
            bool includeCatalog = true)
        {
            var query = _dbContext.Consumables.AsNoTracking();
            if (!includeCatalog) query = query.Where(x => !x.IsCatalog);
            // Case-insensitive, so "oat" finds "Oats" (SQLite's lower() covers ASCII letters).
            var lowered = name.ToLower();
            query = comparison switch
            {
                StringComparisonType.StartsWith => query.Where(x => x.Name.ToLower().StartsWith(lowered)),
                StringComparisonType.EndsWith => query.Where(x => x.Name.ToLower().EndsWith(lowered)),
                StringComparisonType.Contains => query.Where(x => x.Name.ToLower().Contains(lowered)),
                _ => throw new ArgumentOutOfRangeException(nameof(comparison), comparison, null)
            };

            // Only the columns a list needs; no ingredient graph is loaded.
            var rows = await query.Include(x => x.Nutrition).ToListAsync();
            return rows.Select(ToSummary).ToList();
        }

        public async Task<ConsumableSummary?> FindByBarcode(string barcode)
        {
            var row = await _dbContext.Consumables
                .AsNoTracking()
                .Include(x => x.Nutrition)
                .FirstOrDefaultAsync(x => x.Barcode == barcode);
            return row == null ? null : ToSummary(row);
        }

        public async Task<ConsumableSummary?> FindBySourceId(string sourceId)
        {
            var row = await _dbContext.Consumables
                .AsNoTracking()
                .Include(x => x.Nutrition)
                .FirstOrDefaultAsync(x => x.SourceId == sourceId);
            return row == null ? null : ToSummary(row);
        }

        private static ConsumableSummary ToSummary(ConsumableEntity x) => new(
            x.Id,
            x.Name,
            x.Description,
            x.ImageUri,
            x.ConsumableType == ConsumableType.Meal ? ConsumableKind.Meal : ConsumableKind.Food,
            x.Barcode,
            x.Nutrition?.ToDomain(),
            x.ServingGrams is { } grams && grams > 0 ? new Serving(x.ServingLabel ?? "serving", grams) : null,
            x.FoodKind,
            x.PackageGrams,
            x.IsCatalog,
            x.SourceId);
    }
}
