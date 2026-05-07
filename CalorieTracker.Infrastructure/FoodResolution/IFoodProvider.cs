namespace CalorieTracker.Infrastructure.FoodResolution;

public interface IFoodProvider
{
    string Name { get; }
    Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct);
}