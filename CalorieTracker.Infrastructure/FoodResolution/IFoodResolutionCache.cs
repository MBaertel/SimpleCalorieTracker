namespace CalorieTracker.Infrastructure.FoodResolution;

public interface IFoodResolutionCache
{
    Task<IEnumerable<FoodResolutionResult>?> GetAsync(FoodQuery query, CancellationToken ct);
    Task StoreAsync(FoodQuery query, IEnumerable<FoodResolutionResult> result, CancellationToken ct);
}