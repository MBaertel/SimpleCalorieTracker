using CalorieTracker.Application.Foods;

namespace CalorieTracker.Infrastructure.FoodResolution;

public class ExternalFoodResolver(CascadingFoodResolver resolver) : IExternalFoodResolver
{
    public async Task<FoodResultDto?> ResolveAsync(SearchFoodsQuery query, CancellationToken ct = default)
    {
        var foodQuery = new FoodQuery(query.Barcode, query.Name);
        var result    = await resolver.ResolveAsync(foodQuery, ct);
        if (result is null) return null;

        return new FoodResultDto(
            Id:               Guid.Empty,
            Name:             result.Name,
            Description:      null,
            NutritionPer100g: result.Nutrition,
            Barcode:          result.Barcode,
            IsExternal:       true);
    }
}