using Domain.Foods;
using Infrastructure.Services.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class ConsumableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        public string ImageUri { get; set; }

        public ConsumableType ConsumableType { get; set; }

        public NutritionEntity Nutrition { get; set; }
        public string? Barcode { get; set; }

        public List<IngredientEntity> IngredientEntities { get; set; }

        public async Task<Consumable> ToDomain(IConsumableRepository repository)
        {
            return ConsumableType switch
            {
                ConsumableType.Food => ToFood(),
                ConsumableType.Meal => await ToMeal(repository),
            };
        }

        private Food ToFood()
        {
            return new Food(Id, Name, Description, ImageUri, Nutrition.ToDomain(),Barcode);
        }

        private async Task<Meal> ToMeal(IConsumableRepository repository)
        {
            var ingredients = new List<Ingredient>();
            foreach (var ingredient in IngredientEntities)
            {
                ingredients.Add(await ingredient.ToDomain(repository));
            }
            return new Meal(Id, Name, Description, ImageUri,ingredients);
        }
    }
}
