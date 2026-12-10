namespace Domain.Types
{
    public enum Micronutrient
    {
        VitaminA,
        VitaminC,
        VitaminD,
        VitaminE,
        VitaminK,
        Thiamin,
        Riboflavin,
        Niacin,
        VitaminB6,
        Folate,
        VitaminB12,
        Calcium,
        Iron,
        Magnesium,
        Zinc,
        Potassium,
        Sodium,
        Phosphorus,
        Selenium,
        Iodine,
        Copper
    }

    public enum MicronutrientUnit
    {
        Milligram,
        Microgram
    }

    /// <summary>
    /// Reference daily amount for adults. For most nutrients it is a target to reach;
    /// for <see cref="IsUpperLimit"/> nutrients (sodium) it is a maximum not to exceed.
    /// Amounts are always expressed in <see cref="Unit"/>.
    /// </summary>
    public sealed record MicronutrientInfo(
        Micronutrient Nutrient,
        string Name,
        MicronutrientUnit Unit,
        decimal ReferenceAmount,
        bool IsUpperLimit = false)
    {
        public string UnitSymbol => Unit == MicronutrientUnit.Milligram ? "mg" : "µg";

        /// <summary>Grams to this nutrient's unit (food databases usually report grams).</summary>
        public decimal FromGrams(decimal grams) =>
            grams * (Unit == MicronutrientUnit.Milligram ? 1_000m : 1_000_000m);
    }

    public static class Micronutrients
    {
        /// <summary>Adult reference intakes (EU NRVs, sodium as a WHO-style upper limit).</summary>
        public static IReadOnlyList<MicronutrientInfo> All { get; } = new[]
        {
            new MicronutrientInfo(Micronutrient.VitaminA, "Vitamin A", MicronutrientUnit.Microgram, 800),
            new MicronutrientInfo(Micronutrient.VitaminC, "Vitamin C", MicronutrientUnit.Milligram, 80),
            new MicronutrientInfo(Micronutrient.VitaminD, "Vitamin D", MicronutrientUnit.Microgram, 15),
            new MicronutrientInfo(Micronutrient.VitaminE, "Vitamin E", MicronutrientUnit.Milligram, 12),
            new MicronutrientInfo(Micronutrient.VitaminK, "Vitamin K", MicronutrientUnit.Microgram, 75),
            new MicronutrientInfo(Micronutrient.Thiamin, "Thiamin (B1)", MicronutrientUnit.Milligram, 1.1m),
            new MicronutrientInfo(Micronutrient.Riboflavin, "Riboflavin (B2)", MicronutrientUnit.Milligram, 1.4m),
            new MicronutrientInfo(Micronutrient.Niacin, "Niacin (B3)", MicronutrientUnit.Milligram, 16),
            new MicronutrientInfo(Micronutrient.VitaminB6, "Vitamin B6", MicronutrientUnit.Milligram, 1.4m),
            new MicronutrientInfo(Micronutrient.Folate, "Folate", MicronutrientUnit.Microgram, 200),
            new MicronutrientInfo(Micronutrient.VitaminB12, "Vitamin B12", MicronutrientUnit.Microgram, 2.5m),
            new MicronutrientInfo(Micronutrient.Calcium, "Calcium", MicronutrientUnit.Milligram, 800),
            new MicronutrientInfo(Micronutrient.Iron, "Iron", MicronutrientUnit.Milligram, 11),
            new MicronutrientInfo(Micronutrient.Magnesium, "Magnesium", MicronutrientUnit.Milligram, 375),
            new MicronutrientInfo(Micronutrient.Zinc, "Zinc", MicronutrientUnit.Milligram, 10),
            new MicronutrientInfo(Micronutrient.Potassium, "Potassium", MicronutrientUnit.Milligram, 2000),
            new MicronutrientInfo(Micronutrient.Sodium, "Sodium", MicronutrientUnit.Milligram, 2000, IsUpperLimit: true),
            new MicronutrientInfo(Micronutrient.Phosphorus, "Phosphorus", MicronutrientUnit.Milligram, 700),
            new MicronutrientInfo(Micronutrient.Selenium, "Selenium", MicronutrientUnit.Microgram, 55),
            new MicronutrientInfo(Micronutrient.Iodine, "Iodine", MicronutrientUnit.Microgram, 150),
            new MicronutrientInfo(Micronutrient.Copper, "Copper", MicronutrientUnit.Milligram, 1),
        };

        private static readonly Dictionary<Micronutrient, MicronutrientInfo> ByNutrient = All.ToDictionary(x => x.Nutrient);

        public static MicronutrientInfo Get(Micronutrient nutrient) => ByNutrient[nutrient];

        /// <summary>Sodium makes up 40 % of table salt by weight.</summary>
        public static decimal SodiumMgFromSaltGrams(decimal saltGrams) => saltGrams * 400m;
    }
}
