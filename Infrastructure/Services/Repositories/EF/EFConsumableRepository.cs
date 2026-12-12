using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFConsumableRepository : IConsumableRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFConsumableRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Consumable?> Get(Guid id)
        {
            var consumable = await _dbContext.Consumables
                .AsNoTracking()
                .Include(x => x.Nutrition)
                .Include(x => x.IngredientEntities)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (consumable == null) return null;

            return await consumable.ToDomain(this);
        }

        public async Task<Guid?> Add(Consumable consumable)
        {
            try
            {
                var entity = await CreateEntity(consumable);
                _dbContext.Add(entity);
                await _dbContext.SaveChangesAsync();
                _dbContext.ChangeTracker.Clear();
                return entity.Id;
            }
            catch (Exception)
            {
                _dbContext.ChangeTracker.Clear();
                return null;
            }
        }

        public async Task<bool> Update(Consumable consumable)
        {
            try
            {
                var entity = await _dbContext.Consumables
                    .Include(x => x.Nutrition)
                    .Include(x => x.IngredientEntities)
                    .FirstOrDefaultAsync(x => x.Id == consumable.Id);
                if (entity == null) return false;

                entity.Name = consumable.Name;
                entity.Description = consumable.Description;
                entity.ImageUri = consumable.ImageUri;

                switch (consumable)
                {
                    case Food food:
                        if (entity.Nutrition == null)
                            // Added explicitly: a new row with its key already set would otherwise be treated as existing.
                            entity.Nutrition = _dbContext.Nutrition.Add(NutritionEntity.FromDomain(food.Id, food.NutritionPer100g)).Entity;
                        else
                            entity.Nutrition.CopyFrom(food.NutritionPer100g);
                        ApplyFood(entity, food);
                        break;

                    case Meal meal:
                        _dbContext.Ingredients.RemoveRange(entity.IngredientEntities);
                        var ingredients = await CreateIngredients(meal);
                        _dbContext.Ingredients.AddRange(ingredients);
                        entity.IngredientEntities = ingredients;
                        entity.CookedWeightGrams = meal.CookedWeightGrams;
                        entity.Portions = meal.Portions;
                        break;
                }

                await _dbContext.SaveChangesAsync();
                _dbContext.ChangeTracker.Clear();
                return true;
            }
            catch (Exception)
            {
                _dbContext.ChangeTracker.Clear();
                return false;
            }
        }

        public async Task<bool> Delete(Guid id)
        {
            try
            {
                var toDelete = await _dbContext.Consumables.FirstOrDefaultAsync(x => x.Id == id);
                if (toDelete == null) return false;

                _dbContext.Consumables.Remove(toDelete);
                await _dbContext.SaveChangesAsync();
                _dbContext.ChangeTracker.Clear();
                return true;
            }
            catch (Exception)
            {
                // Typically: still used as an ingredient of a meal (restricted delete).
                _dbContext.ChangeTracker.Clear();
                return false;
            }
        }

        private async Task<ConsumableEntity> CreateEntity(Consumable consumable)
        {
            var entity = new ConsumableEntity
            {
                Id = consumable.Id,
                Name = consumable.Name,
                Description = consumable.Description,
                ImageUri = consumable.ImageUri,
            };

            switch (consumable)
            {
                case Food food:
                    entity.ConsumableType = ConsumableType.Food;
                    entity.Nutrition = NutritionEntity.FromDomain(food.Id, food.NutritionPer100g);
                    ApplyFood(entity, food);
                    break;

                case Meal meal:
                    entity.ConsumableType = ConsumableType.Meal;
                    entity.IngredientEntities = await CreateIngredients(meal);
                    entity.CookedWeightGrams = meal.CookedWeightGrams;
                    entity.Portions = meal.Portions;
                    break;

                default:
                    throw new NotSupportedException($"Can't store a {consumable.GetType().Name}.");
            }

            return entity;
        }

        private static void ApplyFood(ConsumableEntity entity, Food food) => entity.CopyFoodDetails(food);

        private async Task<List<IngredientEntity>> CreateIngredients(Meal meal)
        {
            var result = new List<IngredientEntity>();
            foreach (var ingredient in meal.Ingredients)
            {
                // Ingredients that aren't saved yet are saved along with the meal.
                var exists = _dbContext.Consumables.Local.Any(x => x.Id == ingredient.Consumable.Id)
                    || await _dbContext.Consumables.AnyAsync(x => x.Id == ingredient.Consumable.Id);
                if (!exists)
                    _dbContext.Add(await CreateEntity(ingredient.Consumable));

                result.Add(new IngredientEntity
                {
                    Id = Guid.NewGuid(),
                    MealId = meal.Id,
                    ConsumableId = ingredient.Consumable.Id,
                    Grams = ingredient.Grams,
                    Position = result.Count,
                    Quantity = ingredient.Amount?.Quantity,
                    Unit = ingredient.Amount?.Unit,
                });
            }
            return result;
        }
    }
}
