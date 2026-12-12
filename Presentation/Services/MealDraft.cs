using Domain.Foods;

namespace Presentation.Services
{
    /// <summary>One ingredient of a meal being put together: its weight, and the amount as entered (e.g. 1.5 cup).</summary>
    public sealed record DraftIngredient(Consumable Consumable, decimal Grams, Amount? Amount = null)
    {
        public Ingredient ToIngredient() => new(Consumable, Grams, Amount);

        /// <summary>"1½ cups", or "150 g".</summary>
        public string AmountText => ToIngredient().AmountText;
    }

    /// <summary>
    /// The new meal currently being cooked ("Cooking now"). Lives for the app's lifetime so the
    /// meal survives leaving the editor, e.g. to scan the next ingredient.
    /// </summary>
    public sealed class MealDraft
    {
        private readonly List<DraftIngredient> _ingredients = new();

        public event EventHandler? Changed;

        public string Name { get; private set; } = string.Empty;
        public string CookedWeight { get; private set; } = string.Empty;
        public string Portions { get; private set; } = string.Empty;
        public IReadOnlyList<DraftIngredient> Ingredients => _ingredients;

        public bool IsStarted => _ingredients.Count > 0 || !string.IsNullOrWhiteSpace(Name);
        public decimal RawWeightGrams => _ingredients.Sum(x => x.Grams);
        public decimal Calories => _ingredients.Sum(x => x.Consumable.GetNutrition(x.Grams).Calories);

        public void Update(string name, string cookedWeight, string portions)
        {
            Name = name ?? string.Empty;
            CookedWeight = cookedWeight ?? string.Empty;
            Portions = portions ?? string.Empty;
            OnChanged();
        }

        public void Add(DraftIngredient ingredient)
        {
            _ingredients.Add(ingredient);
            OnChanged();
        }

        public void Replace(int index, DraftIngredient ingredient)
        {
            _ingredients[index] = ingredient;
            OnChanged();
        }

        public void RemoveAt(int index)
        {
            _ingredients.RemoveAt(index);
            OnChanged();
        }

        public void Clear()
        {
            _ingredients.Clear();
            Name = CookedWeight = Portions = string.Empty;
            OnChanged();
        }

        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
