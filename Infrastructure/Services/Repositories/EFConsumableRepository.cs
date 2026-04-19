using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Infrastructure.Services.Repositories.Enum;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories
{
    public class EFConsumableRepository : IConsumbaleRepository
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

            consumables.Select(x => x.ToDomain(this));
            return (IEnumerable<Consumable>)consumables.ToListAsync();
        }

        public async Task<Consumable> GetConsumable(Guid id)
        {
            var consumable = await _dbContext.Consumables
                .Include(x => x.Nutrition)
                .Include(x => x.IngredientEntities)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (consumable == null) return null;
            return consumable.ToDomain(this);
        }

        public async Task<Guid?> InsertConsumable(Consumable consumable)
        {
            var entity = new ConsumableEntity()
            {
                Id = Guid.NewGuid(),
                Description = consumable.Description,
                ImageUri = consumable.ImageUri,
                Name = consumable.Name,
                IngredientEntities = GetIngredients(consumable),
                Nutrition = GetNutrition(consumable),
            };

            try
            {
                _dbContext.Consumables.Add(entity);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return null;
            }

            return consumable.Id;
        }

        private List<IngredientEntity> GetIngredients(Consumable consumable)
        {
            var ingredients = new List<IngredientEntity>();
            if(consumable is Meal meal)
            {
                meal.Ingredients.ForEach(x =>
                {
                    ingredients.Add(new IngredientEntity()
                    {
                        Id = Guid.NewGuid(),
                        MealId = meal.Id,
                        ConsumableId = x.Consumable.Id,
                        Grams = x.Grams,
                    });
                });
            }

            return ingredients;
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
                entity.IngredientEntities = GetIngredients(consumable);

                entity.Name = consumable.Name;
                entity.Description = consumable.Description;
                entity.ImageUri = consumable.ImageUri;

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
