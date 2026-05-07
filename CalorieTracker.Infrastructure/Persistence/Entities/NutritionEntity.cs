using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class NutritionEntity
{
    public Guid    Id           { get; set; }
    public Guid    ConsumableId { get; set; }
    public decimal Calories     { get; set; }
    public decimal Protein      { get; set; }
    public decimal Carbs        { get; set; }
    public decimal Fat          { get; set; }
    public decimal Sugar        { get; set; }
    public decimal Salt         { get; set; }
    public decimal Fiber        { get; set; }

    public Nutrition ToDomain() =>
        new(Calories, Protein, Carbs, Fat, Sugar, Salt, Fiber);
}
