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

            var external = (await resolver.ResolveAsync(new FoodQuery(query.Barcode), ct)).FirstOrDefault();
            return external is null ? [] : [ToDto(external.Consumable, isExternal: true)];
        }

        if (query.Name is not null)
        {
            var results = new List<FoodResultDto>();

            var local = await consumables.SearchAsync(query.Name, ct);
            results = results.Concat(local.Select(x => ToDto(x, false))).ToList();

            if (local.Count < 20)
            {
                var remaining = 20 - local.Count;
                var external = await resolver.ResolveAsync(new FoodQuery(null, query.Name,remaining), ct);
                results = results.Concat(external.Select(x => ToDto(x.Consumable, true))).ToList();
            }

            foreach (var item in results.Where(x => x.IsExternal))
            {
                var consumable = item.Consumable;

                if(consumable is Food food)
                {
                    await AddAsync(new AddFoodCommand(
                            food.Name,
                            food.Description,
                            food.NutritionPer100g,
                            food.Barcode),
                        ct);
                }
            }

            return results.AsReadOnly();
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