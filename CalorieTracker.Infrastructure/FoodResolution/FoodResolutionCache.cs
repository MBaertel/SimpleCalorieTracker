using System.Text.Json;
using CalorieTracker.Infrastructure.Persistence;
using CalorieTracker.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Infrastructure.FoodResolution;

public class FoodResolutionCache(CalorieDbContext db) : IFoodResolutionCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromDays(30);

    public async Task<FoodResolutionResult?> GetAsync(FoodQuery query, CancellationToken ct)
    {
        var key    = BuildKey(query);
        var entity = await db.ResolvedFoods.FirstOrDefaultAsync(x => x.QueryKey == key, ct);

        if (entity is null) return null;

        if (entity.ExpiresAt < DateTimeOffset.UtcNow)
        {
            db.ResolvedFoods.Remove(entity);
            await db.SaveChangesAsync(ct);
            return null;
        }

        return JsonSerializer.Deserialize<FoodResolutionResult>(entity.ResultJson);
    }

    public async Task StoreAsync(FoodQuery query, FoodResolutionResult result, CancellationToken ct)
    {
        var key    = BuildKey(query);
        var now    = DateTimeOffset.UtcNow;
        var json   = JsonSerializer.Serialize(result);
        var entity = await db.ResolvedFoods.FirstOrDefaultAsync(x => x.QueryKey == key, ct);

        if (entity is not null)
        {
            entity.ResultJson = json;
            entity.ResolvedAt = now;
            entity.ExpiresAt  = now.Add(Ttl);
        }
        else
        {
            db.ResolvedFoods.Add(new ResolvedFoodEntity
            {
                Id         = Guid.NewGuid(),
                QueryKey   = key,
                ResultJson = json,
                ResolvedAt = now,
                ExpiresAt  = now.Add(Ttl),
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static string BuildKey(FoodQuery query) =>
        query.Barcode is not null
            ? $"barcode:{query.Barcode}"
            : $"name:{query.Name?.ToLowerInvariant()}";
}