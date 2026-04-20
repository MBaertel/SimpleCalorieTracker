using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Infrastructure.Services.Repositories.Enum;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFConsumableRepository : IConsumableRepository
    {
        private CalorieDbContext _dbContext;

        public EFConsumableRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> DeleteConsumable(Consumable consumable)
        {
            var toDelete = await _dbContext.Consumables.FirstOrDefaultAsync(x => x.Id == consumable.Id);
            if (toDelete == null) return false;
            
            _dbContext.Consumables.Remove(toDelete);

            try
            {
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<bool> DeleteConsumbale(Guid id)
        {
            var toDelete = await _dbContext.Consumables.FirstOrDefaultAsync(x => x.Id == id);
            if (toDelete == null) return false;

            _dbContext.Consumables.Remove(toDelete);

            try
            {
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<IEnumerable<Consumable>> GetByName(string name, StringComparisonType comparator = StringComparisonType.StarsWith)
        {
            var consumables = comparator switch
            {
                StringComparisonType.StarsWith => _dbContext.Consumables
                    .AsNoTracking()
                    .Where(x => x.Name.StartsWith(name))
                    .Include(x => x.IngredientEntities)
                    .Include(x => x.Nutrition),
                StringComparisonType.EndsWith => _dbContext.Consumables
                    .AsNoTracking()
                    .Where(x => x.Name.StartsWith(name))
                    .Include(x => x.IngredientEntities)
                    .Include(x => x.Nutrition),
                StringComparisonType.Contains => _dbContext.Consumables
                    .AsNoTracking()
                    .Where(x => x.Name.StartsWith(name))
                    .Include(x => x.IngredientEntities)
                    .Include(x => x.Nutrition),
            };

            var domainConsumables = new List<Consumable>();
            foreach (var consumable in await consumables.ToListAsync())
            {
                domainConsumables.Add(await consumable.ToDomain(this));
            }
            return domainConsumables;
        }

        public async Task<Consumable> GetConsumable(Guid id)
        {
            var consumable = await _dbContext.Consumables
                .Include(x => x.Nutrition)
                .Include(x => x.IngredientEntities)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (consumable == null) return null;
            return await consumable.ToDomain(this);
        }

        public async Task<Guid?> InsertConsumable(Consumable consumable)
        {
            try
            {
                var entity = await CreateConsumableEntity(consumable);
    
                _dbContext.Add(entity);
                await _dbContext.SaveChangesAsync();
                
                return entity.Id;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private async Task<ConsumableEntity> CreateConsumableEntity(Consumable consumable)
        {
                var entity = new ConsumableEntity()
                {
                    Id = consumable.Id,
                    Name = consumable.Name,
                    Description = consumable.Description,
                    ImageUri = consumable.ImageUri,
                    ConsumableType = GetConsumableType(consumable.GetType())
                };

            if(entity.ConsumableType == ConsumableType.Meal)
            {
                entity.IngredientEntities = await UpdateIngredients(consumable);
            }
            if(entity.ConsumableType == ConsumableType.Food)
            {
                entity.Nutrition = GetNutrition(consumable);
                entity.Barcode = (consumable as Food)?.Barcode;
            }

            return entity;
        }

        private async Task<List<IngredientEntity>> UpdateIngredients(Consumable consumable)
        {
            var ingredientsResult = new List<IngredientEntity>();
            if (consumable is Meal meal)
            {
                foreach (var ingredient in meal.Ingredients)
                {
                    var consumableEntity = await _dbContext.Consumables
                        .FirstOrDefaultAsync(x => x.Id == ingredient.Consumable.Id);

                    if (consumableEntity == null)
                    {
                        consumableEntity = await CreateConsumableEntity(ingredient.Consumable);

                        _dbContext.Add(consumableEntity);
                    }

                    var ingredientEntity = new IngredientEntity()
                    {
                        Id = Guid.NewGuid(),
                        MealId = consumable.Id,
                        Consumable = consumableEntity,
                        ConsumableId = consumableEntity.Id,
                        Grams = ingredient.Grams,
                    };

                    ingredientsResult.Add(ingredientEntity);
                }
            }
            return ingredientsResult;
        }

        private NutritionEntity GetNutrition(Consumable consumable)
        {
            if(consumable is Food food)
            {
                return new NutritionEntity()
                {
                    Id = Guid.NewGuid(),
                    ConsumableId = food.Id,
                    Calories = food.NutritionPer100g.Calories,
                    Carbs = food.NutritionPer100g.Carbs,
                    Fat = food.NutritionPer100g.Fat,
                    Protein = food.NutritionPer100g.Protein,
                    Fiber = food.NutritionPer100g.Fiber,
                    Salt = food.NutritionPer100g.Salt,
                    Sugar = food.NutritionPer100g.Sugar,
                };
            }
            else
            {
                return null;
            }
        }

        private ConsumableType GetConsumableType(Type type)
        {
            if (type == typeof(Food)) return ConsumableType.Food;
            if (type == typeof(Meal)) return ConsumableType.Meal;
            return ConsumableType.None;
        }

        public async Task<bool> UpdateConsumable(Consumable consumable)
        {
            try
            {
                var entity = await _dbContext.Consumables
                    .Include(x => x.Nutrition)
                    .Include(x => x.IngredientEntities)
                    .FirstOrDefaultAsync(x => x.Id == consumable.Id);
                if (entity == null) return false;

                entity.Nutrition = GetNutrition(consumable);
                entity.IngredientEntities = await UpdateIngredients(consumable);

                entity.Name = consumable.Name;
                entity.Description = consumable.Description;
                entity.ImageUri = consumable.ImageUri;

                if(entity.ConsumableType == ConsumableType.Food)
                    entity.Barcode = (consumable as Food)?.Barcode;

                await _dbContext.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                return false;
            } 
        }
    }
}
