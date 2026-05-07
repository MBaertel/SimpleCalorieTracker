using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;

namespace CalorieTracker.Application.Foods;

public class FoodService(
    IConsumableRepository consumables,
    IExternalFoodResolver resolver) : IFoodService
{
    public async Task<IReadOnlyList<FoodResultDto>> SearchAsync(
        SearchFoodsQuery query, CancellationToken ct = default)
    {
        if (query.Barcode is not null)
        {
            var local = await consumables.GetByBarcodeAsync(query.Barcode, ct);
            if (local is not null) return [ToDto(local)];

            var external = await resolver.ResolveAsync(query, ct);
            return external is null ? [] : [external];
        }

        if (query.Name is not null)
        {
            var results = await consumables.SearchAsync(query.Name, ct);
            return results.Select(ToDto).ToList();
        }

        return [];
    }

    public async Task<FoodResultDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var consumable = await consumables.GetByIdAsync(id, ct);
        return consumable is null ? null : ToDto(consumable);
    }

    public async Task<Guid> AddAsync(AddFoodCommand command, CancellationToken ct = default)
    {
        var id   = Guid.NewGuid();
        var food = new Food(id, command.Name, command.Description, string.Empty,
                            command.NutritionPer100g, command.Barcode);
        await consumables.AddAsync(food, ct);
        return id;
    }

    private static FoodResultDto ToDto(Consumable c) =>
        new(c.Id, c.Name, c.Description, c.GetNutrition(100m), (c as Food)?.Barcode);
}