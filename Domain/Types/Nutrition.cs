namespace Domain.Types
{
    /// <summary>
    /// Macronutrients in grams (calories in kcal) plus whatever micronutrients are known.
    /// </summary>
    public struct Nutrition
    {
        public decimal Calories;
        public decimal Protein;
        public decimal Carbs;
        public decimal Fat;
        public decimal Sugar;
        public decimal Salt;
        public decimal Fiber;
        private MicronutrientAmounts? _micronutrients;

        public Nutrition(decimal calories, decimal protein, decimal carbs, decimal fat, decimal sugar, decimal salt, decimal fiber,
            MicronutrientAmounts? micronutrients = null)
        {
            Calories = calories;
            Protein = protein;
            Carbs = carbs;
            Fat = fat;
            Sugar = sugar;
            Salt = salt;
            Fiber = fiber;
            _micronutrients = micronutrients;
        }

        /// <summary>Never null; empty when nothing is known (also for <c>default(Nutrition)</c>).</summary>
        public MicronutrientAmounts Micronutrients
        {
            readonly get => _micronutrients ?? MicronutrientAmounts.Empty;
            set => _micronutrients = value;
        }

        public static Nutrition operator +(Nutrition a, Nutrition b) =>
            new Nutrition(
                    a.Calories + b.Calories,
                    a.Protein + b.Protein,
                    a.Carbs + b.Carbs,
                    a.Fat + b.Fat,
                    a.Sugar + b.Sugar,
                    a.Salt + b.Salt,
                    a.Fiber + b.Fiber,
                    a.Micronutrients + b.Micronutrients
                );

        public static Nutrition operator *(Nutrition a, decimal b) =>
            new Nutrition(
                    a.Calories * b,
                    a.Protein * b,
                    a.Carbs * b,
                    a.Fat * b,
                    a.Sugar * b,
                    a.Salt * b,
                    a.Fiber * b,
                    a.Micronutrients * b
                );
    }
}
