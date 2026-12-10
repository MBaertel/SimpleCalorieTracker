using Domain.Types;

namespace Infrastructure.Persistence.Entities
{
    internal class NutritionEntity
    {
        public Guid Id { get; set; }
        public Guid ConsumableId { get; set; }
        public decimal Calories { get; set; }
        public decimal Protein { get; set; }
        public decimal Carbs { get; set; }
        public decimal Fat { get; set; }
        public decimal Sugar { get; set; }
        public decimal Salt { get; set; }
        public decimal Fiber { get; set; }
        public MicronutrientAmounts Micronutrients { get; set; } = MicronutrientAmounts.Empty;

        public Nutrition ToDomain() =>
            new Nutrition(Calories, Protein, Carbs, Fat, Sugar, Salt, Fiber, Micronutrients);

        public static NutritionEntity FromDomain(Guid consumableId, Nutrition n) => new()
        {
            Id = Guid.NewGuid(),
            ConsumableId = consumableId,
            Calories = n.Calories,
            Protein = n.Protein,
            Carbs = n.Carbs,
            Fat = n.Fat,
            Sugar = n.Sugar,
            Salt = n.Salt,
            Fiber = n.Fiber,
            Micronutrients = n.Micronutrients,
        };

        public void CopyFrom(Nutrition n)
        {
            Calories = n.Calories;
            Protein = n.Protein;
            Carbs = n.Carbs;
            Fat = n.Fat;
            Sugar = n.Sugar;
            Salt = n.Salt;
            Fiber = n.Fiber;
            Micronutrients = n.Micronutrients;
        }
    }
}
