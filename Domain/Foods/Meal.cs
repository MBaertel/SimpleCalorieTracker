using Domain.Types;

namespace Domain.Foods
{
    /// <summary>
    /// A recipe made of ingredients. Like a food, it is measured in grams: its nutrition per 100 g
    /// is the ingredients' total nutrition spread over the finished (cooked) weight.
    /// </summary>
    public class Meal : Consumable
    {
        private decimal? _cookedWeightGrams;
        private int? _portions;

        public List<Ingredient> Ingredients { get; private set; }

        public Meal(Guid id, string name, string? description, string imageUri, IEnumerable<Ingredient>? ingredients = null,
            decimal? cookedWeightGrams = null, int? portions = null)
            : base(id, name, description, imageUri)
        {
            Ingredients = ingredients?.ToList() ?? new();
            CookedWeightGrams = cookedWeightGrams;
            Portions = portions;
        }

        /// <summary>
        /// Weight of the finished meal when it was weighed. Cooking changes weight (water evaporates or is absorbed),
        /// so this can differ from <see cref="RawWeightGrams"/>. Null means "not weighed".
        /// </summary>
        public decimal? CookedWeightGrams
        {
            get => _cookedWeightGrams;
            set => _cookedWeightGrams = value is null or > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(CookedWeightGrams), "The cooked weight must be more than 0 g.");
        }

        /// <summary>How many portions the recipe makes, if it is portioned.</summary>
        public int? Portions
        {
            get => _portions;
            set => _portions = value is null or > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(Portions), "A meal has at least one portion.");
        }

        /// <summary>Sum of the ingredient weights.</summary>
        public decimal RawWeightGrams => Ingredients.Sum(x => x.Grams);

        /// <summary>Weight of the whole recipe: the cooked weight if weighed, otherwise the sum of the ingredients.</summary>
        public decimal TotalWeightGrams => CookedWeightGrams ?? RawWeightGrams;

        public decimal? PortionGrams => Portions is { } portions && TotalWeightGrams > 0 ? TotalWeightGrams / portions : null;

        /// <summary>Nutrition of the whole recipe.</summary>
        public Nutrition TotalNutrition =>
            Ingredients.Aggregate(new Nutrition(), (total, x) => total + x.Consumable.GetNutrition(x.Grams));

        public Nutrition NutritionPer100g => GetNutrition(100);

        public override Nutrition GetNutrition(decimal grams)
        {
            var total = TotalWeightGrams;
            return total <= 0 ? new Nutrition() : TotalNutrition * (grams / total);
        }

        public override decimal? DefaultAmountGrams => PortionGrams ?? (TotalWeightGrams > 0 ? TotalWeightGrams : null);

        public override IReadOnlyList<Measure> Measures
        {
            get
            {
                var result = new List<Measure>();
                if (PortionGrams is { } portion) result.Add(new Measure(Foods.Measures.PortionName, portion, MeasureKind.Count));
                if (TotalWeightGrams > 0) result.Add(new Measure(Foods.Measures.WholeRecipeName, TotalWeightGrams, MeasureKind.Count));
                result.AddRange(Foods.Measures.Weights);
                return result;
            }
        }
    }
}
