using CalorieTracker.Domain.Types;

namespace CalorieTracker.Domain.Foods;

public class Meal : Consumable
{
    public List<Ingredient> Ingredients { get; private set; }

    public Meal(Guid id, string name, string? description, string imageUri,
                IEnumerable<Ingredient>? ingredients = null)
        : base(id, name, description, imageUri)
    {
        Ingredients = ingredients?.ToList() ?? [];
    }

    public override Nutrition GetNutrition(decimal grams)
    {
        if (Ingredients.Count == 0) return new Nutrition();

        var totalWeight = Ingredients.Sum(i => i.Grams);
        if (totalWeight == 0) return new Nutrition();

        var total = Ingredients.Aggregate(new Nutrition(),
            (acc, i) => acc + i.Consumable.GetNutrition(i.Grams));

        return total * (grams / totalWeight);
    }
}
