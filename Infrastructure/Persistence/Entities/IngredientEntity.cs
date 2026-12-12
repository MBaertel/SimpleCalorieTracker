using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;

namespace Infrastructure.Persistence.Entities
{
    internal class IngredientEntity
    {
        public Guid Id { get; set; }
        public Guid MealId { get; set; }
        public Guid ConsumableId { get; set; }
        public ConsumableEntity? Consumable { get; set; }
        public decimal Grams { get; set; }
        /// <summary>Order in the recipe, from 0.</summary>
        public int Position { get; set; }
        /// <summary>The amount as entered (e.g. 1.5 "cup"); null when entered in grams.</summary>
        public decimal? Quantity { get; set; }
        public string? Unit { get; set; }

        public async Task<Ingredient?> ToDomain(IConsumableRepository repository)
        {
            var consumable = await repository.Get(ConsumableId);
            if (consumable == null) return null;
            var amount = Quantity is > 0 && !string.IsNullOrWhiteSpace(Unit) ? new Amount(Quantity.Value, Unit) : null;
            return new Ingredient(consumable, Grams, amount);
        }
    }
}
