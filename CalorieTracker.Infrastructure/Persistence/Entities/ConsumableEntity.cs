using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;

namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class ConsumableEntity
{
    public Guid   Id             { get; set; }
    public string Name           { get; set; } = string.Empty;
    public string? Description   { get; set; }
    public string ImageUri       { get; set; } = string.Empty;
    public ConsumableType ConsumableType { get; set; }
    public NutritionEntity? Nutrition    { get; set; }
    public string? Barcode               { get; set; }
    public List<IngredientEntity> IngredientEntities { get; set; } = [];

    public async Task<Consumable> ToDomain(IConsumableRepository repository,
                                           CancellationToken ct = default) =>
        ConsumableType switch
        {
            ConsumableType.Food => ToFood(),
            ConsumableType.Meal => await ToMeal(repository, ct),
            _                   => throw new InvalidOperationException(
                                        $"Unknown ConsumableType: {ConsumableType}")
        };

    private Food ToFood() =>
        new(Id, Name, Description, ImageUri, Nutrition!.ToDomain(), Barcode);

    private async Task<Meal> ToMeal(IConsumableRepository repository,
                                    CancellationToken ct)
    {
        var ingredients = new List<Ingredient>();
        foreach (var entity in IngredientEntities)
            ingredients.Add(await entity.ToDomain(repository, ct));

        return new Meal(Id, Name, Description, ImageUri, ingredients);
    }
}
