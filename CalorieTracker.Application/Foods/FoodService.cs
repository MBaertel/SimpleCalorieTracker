using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Infrastructure.FoodResolution;

namespace CalorieTracker.Application.Foods;

public class FoodService(
    IConsumableRepository consumables, IFoodResolver resolver) : IFoodService
{
    public async Task<IReadOnlyList<FoodResultDto>> SearchAsync(
        SearchFoodsQuery query, CancellationToken ct = default)
    {
        if (query.Barcode is not null)
        {
            var local = await consumables.GetByBarcodeAsync(query.Barcode, ct);
            if (local is not null) return [ToDto(local, isExternal: false)];

            var external = await resolver.ResolveAsync(new FoodQuery(query.Barcode), ct);
            return external is null ? [] : [ToDto(external.Consumable, isExternal: true)];
        }

        if (query.Name is not null)
        {
            var results = await consumables.SearchAsync(query.Name, ct);
            return results.Select(x => ToDto(x, isExternal: false))
                .ToList()
                .AsReadOnly();
        }

        return [];
    }

    public async Task<FoodResultDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var consumable = await consumables.GetByIdAsync(id, ct);
        return consumable is null ? null : ToDto(consumable, isExternal: false);
    }

    public async Task<Guid> AddAsync(AddFoodCommand command, CancellationToken ct = default)
    {
        var id = Guid.NewGuid();
        var food = new Food(id, command.Name, command.Description,
                            command.NutritionPer100g, command.Barcode);
        await consumables.AddAsync(food, ct);
        return id;
    }

    private static FoodResultDto ToDto(Consumable consumable, bool isExternal) =>
        new(consumable, isExternal);
}