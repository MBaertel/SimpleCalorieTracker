using Domain.Foods;
using Infrastructure.Services.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class IngredientEntity
    {
        public Guid Id { get; set; }
        public Guid MealId { get; set; }
        public Guid ConsumableId { get; set; }

        public ConsumableEntity Consumable { get; set; }

        public decimal Grams { get; set; }

        public async Task<Ingredient> ToDomain(IConsumableRepository repository)
        {
            var consumable = await repository.GetConsumable(ConsumableId);
            return new Ingredient(consumable, Grams);
        }
    }
}
