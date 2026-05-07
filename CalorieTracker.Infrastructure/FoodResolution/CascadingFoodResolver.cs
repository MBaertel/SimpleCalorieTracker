namespace CalorieTracker.Infrastructure.FoodResolution;

public class CascadingFoodResolver(
    IFoodResolutionCache cache,
    IEnumerable<IFoodProvider> providers)
{
    public async Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        var cached = await cache.GetAsync(query, ct);
        if (cached is not null) return cached;

        foreach (var provider in providers)
        {
            var result = await provider.ResolveAsync(query, ct);
            if (result is null) continue;

            await cache.StoreAsync(query, result, ct);
            return result;
        }

        return null;
    }
}