namespace CalorieTracker.Infrastructure.FoodResolution;

/// <summary>
/// No-op cache used in tests and dev scenarios where caching is unwanted.
/// Always reports a cache miss; silently discards stores.
/// </summary>
public class NullFoodResolutionCache : IFoodResolutionCache
{
    public Task<FoodResolutionResult?> GetAsync(FoodQuery query, CancellationToken ct) =>
        Task.FromResult<FoodResolutionResult?>(null);

    public Task StoreAsync(FoodQuery query, FoodResolutionResult result, CancellationToken ct) =>
        Task.CompletedTask;
}