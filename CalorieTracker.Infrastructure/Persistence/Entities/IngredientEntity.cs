using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;

namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class IngredientEntity
{
    public Guid Id           { get; set; }
    public Guid MealId       { get; set; }
    public Guid ConsumableId { get; set; }
    public ConsumableEntity Consumable { get; set; } = null!;
    public decimal Grams     { get; set; }

    public async Task<Ingredient> ToDomain(IConsumableRepository repository,
                                           CancellationToken ct = default)
    {
        var consumable = await repository.GetByIdAsync(ConsumableId, ct)
                         ?? throw new InvalidOperationException(
                                $"Consumable {ConsumableId} not found.");
        return new Ingredient(consumable, Grams);
    }
}
