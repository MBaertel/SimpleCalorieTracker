namespace CalorieTracker.Infrastructure.FoodResolution;

/// <summary>
/// No-op cache used in tests and dev scenarios where caching is unwanted.
/// Always reports a cache miss; silently discards stores.
/// </summary>
public class NullFoodResolutionCache : IFoodResolutionCache
{
    public Task<IEnumerable<FoodResolutionResult>?> GetAsync(FoodQuery query, CancellationToken ct) =>
        Task.FromResult<IEnumerable<FoodResolutionResult>?>(null);

    public Task StoreAsync(FoodQuery query, IEnumerable<FoodResolutionResult> result, CancellationToken ct) =>
        Task.CompletedTask;
}