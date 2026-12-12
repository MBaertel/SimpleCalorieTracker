using Domain.Types;

namespace Domain.Foods
{
    /// <summary>A typical amount of a food, e.g. "slice" = 45 g.</summary>
    public sealed record Serving(string Label, decimal Grams)
    {
        public decimal Grams { get; } = Grams > 0 ? Grams : throw new ArgumentOutOfRangeException(nameof(Grams), "A serving must weigh more than 0 g.");
    }

    /// <summary>What sort of food it is; both are the same <see cref="Food"/> type.</summary>
    public enum FoodKind
    {
        /// <summary>A product: barcode, nutrition label, package size (e.g. from Open Food Facts).</summary>
        Packaged,
        /// <summary>A raw or basic ingredient: flour, an egg, milk (e.g. from the USDA database), with household measures.</summary>
        Raw,
    }

    public class Food : Consumable
    {
        private decimal? _packageGrams;
        private decimal? _density;
        /// <summary>The density came from a qualified volume ("cup, chopped"); a plain one replaces it.</summary>
        private bool _densityIsApproximate;

        public Nutrition NutritionPer100g { get; set; }
        public string? Barcode { get; set; }
        public Serving? Serving { get; set; }
        public FoodKind Kind { get; set; }

        /// <summary>Net weight of a whole package, so amounts can be given as part of one ("½ package").</summary>
        public decimal? PackageGrams
        {
            get => _packageGrams;
            set => _packageGrams = value is null or > 0 ? value : throw new ArgumentOutOfRangeException(nameof(PackageGrams), "A package must weigh more than 0 g.");
        }

        /// <summary>Grams per millilitre, so amounts can be given by volume (cups, tablespoons…). Null if unknown.</summary>
        public decimal? DensityGramsPerMl
        {
            get => _density;
            set
            {
                _density = value is null or > 0 ? value : throw new ArgumentOutOfRangeException(nameof(DensityGramsPerMl), "A density must be more than 0.");
                _densityIsApproximate = false;
            }
        }

        /// <summary>Household measures that aren't plain volumes, e.g. "large" (egg) = 50 g, "slice" = 28 g.</summary>
        public List<Serving> Portions { get; set; } = new();

        /// <summary>Where the food came from, e.g. "usda:173904", so an online food is imported only once.</summary>
        public string? SourceId { get; set; }

        /// <summary>
        /// Comes with the app (the built-in ingredient catalog) rather than added by the user. Catalog foods are found by
        /// search but not listed under "My foods"; editing one makes it the user's own.
        /// </summary>
        public bool IsCatalog { get; set; }

        public Food(Guid id, string name, string? description, string imageUri, Nutrition nutritionPer100g, string? barcode = null,
            Serving? serving = null, FoodKind kind = FoodKind.Packaged)
            : base(id, name, description, imageUri)
        {
            NutritionPer100g = nutritionPer100g;
            Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
            Serving = serving;
            Kind = kind;
        }

        public override Nutrition GetNutrition(decimal grams) => NutritionPer100g * (grams / 100m);

        public override decimal? DefaultAmountGrams => Serving?.Grams ?? Portions.FirstOrDefault()?.Grams;

        public override IReadOnlyList<Measure> Measures
        {
            get
            {
                var result = new List<Measure>();
                void Add(Measure measure)
                {
                    if (result.Find(measure.Name) == null) result.Add(measure);
                }

                if (Serving != null) Add(new Measure(Serving.Label, Serving.Grams, MeasureKind.Count));
                foreach (var portion in Portions) Add(new Measure(portion.Label, portion.Grams, MeasureKind.Count));
                if (PackageGrams is { } package) Add(new Measure(Foods.Measures.PackageName, package, MeasureKind.Count));
                foreach (var weight in Foods.Measures.Weights) Add(weight);
                if (DensityGramsPerMl is { } density)
                    foreach (var volume in Foods.Measures.VolumesFor(density)) Add(volume);
                return result;
            }
        }

        /// <summary>
        /// Sorts household measures: plain volumes ("1 cup" = 81 g) set the density, the rest ("1 large" = 50 g) become portions.
        /// A qualified volume ("1 cup, chopped" = 160 g) becomes a portion, and sets the density only until a plain one comes.
        /// </summary>
        public void AddHouseholdMeasure(decimal amount, string unit, decimal grams, string? description = null)
        {
            if (amount <= 0 || grams <= 0) return;
            // "1 oz" and the like: weights are always offered.
            if (string.IsNullOrWhiteSpace(description) && Foods.Measures.IsWeight(unit)) return;
            var full = string.IsNullOrWhiteSpace(description) ? unit : $"{unit}, {description}";
            if (Foods.Measures.SplitVolume(full) is { } volume)
            {
                var density = Math.Round(grams / (amount * volume.Milliliters), 6);
                if (volume.Qualifier.Length == 0)
                {
                    if (_density == null || _densityIsApproximate) DensityGramsPerMl = density;
                    return;
                }
                if (_density == null)
                {
                    DensityGramsPerMl = density;
                    _densityIsApproximate = true;
                }
            }

            // A one-word description goes first ("large egg"), a longer one after it ("egg (whole without shell)").
            unit = unit.Trim();
            description = description?.Trim();
            var label = string.IsNullOrEmpty(description) ? unit
                : description.Contains(' ') ? $"{unit} ({description})"
                : $"{description} {unit}";
            if (string.IsNullOrWhiteSpace(label) || Portions.Any(x => string.Equals(x.Label, label, StringComparison.OrdinalIgnoreCase))) return;
            Portions.Add(new Serving(label, Math.Round(grams / amount, 2)));
        }
    }
}
