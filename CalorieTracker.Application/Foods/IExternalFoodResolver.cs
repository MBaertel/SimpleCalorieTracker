namespace CalorieTracker.Application.Foods;

public interface IExternalFoodResolver
{
    Task<FoodResultDto?> ResolveAsync(SearchFoodsQuery query, CancellationToken ct = default);
}