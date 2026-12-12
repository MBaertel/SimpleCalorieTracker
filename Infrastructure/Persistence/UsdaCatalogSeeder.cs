using Domain.Foods;
using Infrastructure.Persistence.Entities;
using Infrastructure.Services.WebServices.Usda;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using System.Text.Json;

namespace Infrastructure.Persistence
{
    /// <summary>
    /// Puts the built-in raw-ingredient catalog into the database: about 2,300 basic foods from USDA FoodData Central
    /// (Foundation Foods and SR Legacy: vegetables, fruit, grains, legumes, dairy, eggs, meat and fish cuts, nuts, oils,
    /// spices, baking basics…) with nutrition per 100 g and household measures. Runs once per catalog version; foods the
    /// user already has (same USDA id) are left alone, and a catalog food the user deleted isn't brought back until a new
    /// catalog version.
    /// </summary>
    public static class UsdaCatalogSeeder
    {
        public const string SeedName = "usda-catalog";

        /// <summary>Raise when the catalog resource changes, so existing databases get the new foods.</summary>
        public const int CatalogVersion = 1;

        private const string ResourceName = "usda-foods.json.gz";

        /// <summary>The catalog foods, ready to save (fresh ids, marked as catalog foods).</summary>
        public static IReadOnlyList<Food> LoadCatalog()
        {
            using var resource = typeof(UsdaCatalogSeeder).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");
            using var json = new GZipStream(resource, CompressionMode.Decompress);
            var entries = JsonSerializer.Deserialize<List<CatalogFood>>(json, UsdaFoodDataClient.JsonOptions) ?? new();
            return entries.Select(x => x.ToFood()).OfType<Food>().ToList();
        }

        /// <summary>Adds the catalog if this version hasn't been added yet. Returns the number of foods added.</summary>
        public static async Task<int> SeedAsync(CalorieDbContext db, CancellationToken cancellationToken = default)
        {
            var marker = await db.DataSeeds.FirstOrDefaultAsync(x => x.Name == SeedName, cancellationToken);
            if (marker != null && marker.Version >= CatalogVersion) return 0;

            var existing = (await db.Consumables
                    .Where(x => x.SourceId != null && x.SourceId.StartsWith(UsdaFoodDataClient.SourcePrefix))
                    .Select(x => x.SourceId!)
                    .ToListAsync(cancellationToken))
                .ToHashSet();

            var added = 0;
            foreach (var food in LoadCatalog())
            {
                if (!existing.Add(food.SourceId!)) continue;
                db.Consumables.Add(ConsumableEntity.FromFood(food));
                added++;
            }

            if (marker == null)
                db.DataSeeds.Add(new DataSeedEntity { Name = SeedName, Version = CatalogVersion, SeededAtUtc = DateTime.UtcNow });
            else
            {
                marker.Version = CatalogVersion;
                marker.SeededAtUtc = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return added;
        }

        /// <summary>A catalog entry: a search result's nutrients plus the details' household measures.</summary>
        internal sealed class CatalogFood : UsdaFoodDataClient.SearchFood
        {
            public List<UsdaFoodDataClient.FoodPortion> FoodPortions { get; set; } = new();

            public Food? ToFood()
            {
                if (ToDomain() is not { } food) return null;
                new UsdaFoodDataClient.FoodDetails { FoodPortions = FoodPortions }.AddMeasuresTo(food);
                food.IsCatalog = true;
                return food;
            }
        }
    }
}
