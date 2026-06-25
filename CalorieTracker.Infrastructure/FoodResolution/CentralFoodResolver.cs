namespace CalorieTracker.Infrastructure.FoodResolution;

public class CentralFoodResolver : IFoodResolver
{
    private readonly List<IFoodProvider> _providers;
    private readonly IFoodResolutionCache _cache;

    public CentralFoodResolver(IEnumerable<IFoodProvider> providers, IFoodResolutionCache cache)
    {
        _providers = providers.OrderByDescending(x => x.Priority).ToList();
        _cache = cache;
    }

    public async Task<IEnumerable<FoodResolutionResult>> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        var cached = await _cache.GetAsync(query, ct);
        if (cached is not null) return cached;

        foreach (var provider in _providers)
        {
            var result = await provider.ResolveAsync(query, ct);
            if (result is not null)
            {
                await _cache.StoreAsync(query, result, ct);
                return result;
            }
        }

        return new List<FoodResolutionResult>();
    }
}
