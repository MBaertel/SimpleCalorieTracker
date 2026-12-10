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

        public async Task<Ingredient?> ToDomain(IConsumableRepository repository)
        {
            var consumable = await repository.Get(ConsumableId);
            return consumable == null ? null : new Ingredient(consumable, Grams);
        }
    }
}
