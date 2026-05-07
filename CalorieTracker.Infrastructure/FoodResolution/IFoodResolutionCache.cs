namespace CalorieTracker.Infrastructure.FoodResolution;

public interface IFoodResolutionCache
{
    Task<FoodResolutionResult?> GetAsync(FoodQuery query, CancellationToken ct);
    Task StoreAsync(FoodQuery query, FoodResolutionResult result, CancellationToken ct);
}