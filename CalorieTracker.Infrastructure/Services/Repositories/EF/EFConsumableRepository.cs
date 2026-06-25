using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Infrastructure.Persistence;
using CalorieTracker.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Infrastructure.Services.Repositories.EF;

public class EFConsumableRepository(CalorieDbContext db) : IConsumableRepository
{
    public async Task<Consumable?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await db.Consumables
            .Include(x => x.Nutrition)
            .Include(x => x.IngredientEntities)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        return entity is null ? null : await entity.ToDomain(this, ct);
    }

    public async Task<Consumable?> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        var entity = await db.Consumables
            .Include(x => x.Nutrition)
            .Include(x => x.IngredientEntities)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Barcode == barcode, ct);

        return entity is null ? null : await entity.ToDomain(this, ct);
    }

    public async Task<IReadOnlyList<Consumable>> SearchAsync(string name, CancellationToken ct = default)
    {
        var entities = await db.Consumables
            .Include(x => x.Nutrition)
            .Include(x => x.IngredientEntities)
            .AsNoTracking()
            .Where(x => Microsoft.EntityFrameworkCore.EF.Functions.Like(x.Name, $"%{name}%"))
            .Take(100) 
            .ToListAsync(ct);

        var result = new List<Consumable>(entities.Count);
        foreach (var entity in entities)
            result.Add(await entity.ToDomain(this, ct));

        return result;
    }

    public async Task AddAsync(Consumable consumable, CancellationToken ct = default)
    {
        var entity = await BuildEntity(consumable, ct);
        db.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Consumable consumable, CancellationToken ct = default)
    {
        var entity = await db.Consumables
            .Include(x => x.Nutrition)
            .Include(x => x.IngredientEntities)
            .FirstOrDefaultAsync(x => x.Id == consumable.Id, ct);

        if (entity is null) return;

        entity.Name        = consumable.Name;
        entity.Description = consumable.Description;
        entity.ImageUri    = consumable.ImageUri ?? string.Empty;

        if (consumable is Food food && entity.Nutrition is not null)
        {
            entity.Barcode             = food.Barcode;
            entity.Nutrition.Calories  = food.NutritionPer100g.Calories;
            entity.Nutrition.Protein   = food.NutritionPer100g.Protein;
            entity.Nutrition.Carbs     = food.NutritionPer100g.Carbs;
            entity.Nutrition.Fat       = food.NutritionPer100g.Fat;
            entity.Nutrition.Sugar     = food.NutritionPer100g.Sugar;
            entity.Nutrition.Salt      = food.NutritionPer100g.Salt;
            entity.Nutrition.Fiber     = food.NutritionPer100g.Fiber;
        }
        else
        {
            entity.IngredientEntities = await BuildIngredients(consumable, ct);
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await db.Consumables.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return;
        db.Consumables.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    private async Task<ConsumableEntity> BuildEntity(Consumable consumable, CancellationToken ct)
    {
        var entity = new ConsumableEntity
        {
            Id             = consumable.Id,
            Name           = consumable.Name,
            Description    = consumable.Description,
            ImageUri       = consumable.ImageUri ?? string.Empty,
            ConsumableType = consumable is Food ? ConsumableType.Food : ConsumableType.Meal
        };

        if (consumable is Food food)
        {
            entity.Nutrition = BuildNutrition(food);
            entity.Barcode   = food.Barcode;
        }
        else
        {
            entity.IngredientEntities = await BuildIngredients(consumable, ct);
        }

        return entity;
    }

    private static NutritionEntity? BuildNutrition(Consumable consumable) =>
        consumable is not Food food ? null : new NutritionEntity
        {
            Id           = Guid.NewGuid(),
            ConsumableId = food.Id,
            Calories     = food.NutritionPer100g.Calories,
            Protein      = food.NutritionPer100g.Protein,
            Carbs        = food.NutritionPer100g.Carbs,
            Fat          = food.NutritionPer100g.Fat,
            Sugar        = food.NutritionPer100g.Sugar,
            Salt         = food.NutritionPer100g.Salt,
            Fiber        = food.NutritionPer100g.Fiber,
        };

    private async Task<List<IngredientEntity>> BuildIngredients(Consumable consumable,
                                                                 CancellationToken ct)
    {
        if (consumable is not Meal meal) return [];

        var result = new List<IngredientEntity>();
        foreach (var ingredient in meal.Ingredients)
        {
            var existing = await db.Consumables
                .FirstOrDefaultAsync(x => x.Id == ingredient.Consumable.Id, ct);

            if (existing is null)
            {
                existing = await BuildEntity(ingredient.Consumable, ct);
                db.Add(existing);
            }

            result.Add(new IngredientEntity
            {
                Id           = Guid.NewGuid(),
                MealId       = consumable.Id,
                ConsumableId = existing.Id,
                Consumable   = existing,
                Grams        = ingredient.Grams
            });
        }

        return result;
    }
}
