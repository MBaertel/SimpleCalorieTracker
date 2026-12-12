using System.Globalization;

namespace Domain.Foods
{
    public enum MeasureKind
    {
        /// <summary>g, kg, oz, lb: always available.</summary>
        Weight,
        /// <summary>ml, tsp, tbsp, cup…: needs the food's density.</summary>
        Volume,
        /// <summary>A serving, a package, a meal portion, or a household measure such as "1 large egg".</summary>
        Count,
    }

    /// <summary>A unit an amount of a consumable can be given in, and what one of it weighs.</summary>
    public sealed record Measure(string Name, decimal Grams, MeasureKind Kind)
    {
        public decimal Grams { get; } = Grams > 0 ? Grams : throw new ArgumentOutOfRangeException(nameof(Grams), "A measure must weigh more than 0 g.");

        /// <summary>"150 g", "1 cup", "2 cups", "0.5 package", "1 large".</summary>
        public string Format(decimal quantity)
        {
            var number = Kind == MeasureKind.Weight
                ? Math.Round(quantity, quantity >= 10 ? 0 : 2).ToString("#,0.##", CultureInfo.CurrentCulture)
                : Measures.FormatQuantity(quantity);
            return Kind == MeasureKind.Count || Name is "cup"
                ? $"{number} {Measures.Plural(Name, quantity)}"
                : $"{number} {Name}";
        }
    }

    /// <summary>An amount as the user entered it, e.g. 1.5 cup. The weight is kept alongside it (see <see cref="Ingredient"/>).</summary>
    public sealed record Amount(decimal Quantity, string Unit)
    {
        public decimal Quantity { get; } = Quantity > 0 ? Quantity : throw new ArgumentOutOfRangeException(nameof(Quantity), "An amount must be more than 0.");
        public string Unit { get; } = string.IsNullOrWhiteSpace(Unit) ? throw new ArgumentException("A unit is required.", nameof(Unit)) : Unit.Trim();

        public static Amount InGrams(decimal grams) => new(grams, Measures.GramsName);
    }

    /// <summary>The standard units. Volumes are US customary (a cup is 236.6 ml).</summary>
    public static class Measures
    {
        public const string GramsName = "g";
        public const string PackageName = "package";
        public const string PortionName = "portion";
        public const string WholeRecipeName = "whole recipe";

        public static readonly Measure Gram = new(GramsName, 1, MeasureKind.Weight);

        public static IReadOnlyList<Measure> Weights { get; } = new[]
        {
            Gram,
            new Measure("kg", 1000, MeasureKind.Weight),
            new Measure("oz", 28.3495m, MeasureKind.Weight),
            new Measure("lb", 453.592m, MeasureKind.Weight),
        };

        /// <summary>Millilitres in one of each volume unit.</summary>
        public static IReadOnlyList<(string Name, decimal Milliliters)> Volumes { get; } = new[]
        {
            ("ml", 1m),
            ("l", 1000m),
            ("tsp", 4.92892m),
            ("tbsp", 14.7868m),
            ("fl oz", 29.5735m),
            ("cup", 236.588m),
        };

        /// <summary>
        /// Millilitres in a volume named in free text ("cup", "Tablespoon", "tbsp", "fl oz", "cups, chopped"), or null.
        /// Only a plain unit counts: "cup, chopped" packs differently from "cup", so it isn't a density.
        /// </summary>
        public static decimal? MillilitersIn(string? unit)
        {
            var text = (unit ?? string.Empty).Trim().ToLowerInvariant().TrimEnd('.');
            return text switch
            {
                "ml" or "milliliter" or "millilitre" or "milliliters" or "millilitres" => 1m,
                "l" or "liter" or "litre" or "liters" or "litres" => 1000m,
                "tsp" or "teaspoon" or "teaspoons" => 4.92892m,
                "tbsp" or "tablespoon" or "tablespoons" => 14.7868m,
                "fl oz" or "fluid ounce" or "fluid ounces" or "floz" => 29.5735m,
                "cup" or "cups" => 236.588m,
                "pint" or "pints" or "pt" => 473.176m,
                "quart" or "quarts" or "qt" => 946.353m,
                _ => null,
            };
        }

        /// <summary>
        /// Splits a household measure into a volume and what qualifies it: "cup, chopped" → (236.6 ml, "chopped"),
        /// "tbsp" → (14.8 ml, ""), "cup slices" → (236.6 ml, "slices"). Null when it doesn't start with a volume.
        /// </summary>
        public static (decimal Milliliters, string Qualifier)? SplitVolume(string? measure)
        {
            var text = (measure ?? string.Empty).Trim();
            foreach (var length in new[] { 2, 1 })
            {
                var words = text.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length < length) continue;
                var head = string.Join(" ", words.Take(length));
                if (MillilitersIn(head) is not { } ml) continue;
                var rest = text[(text.IndexOf(words[length - 1], StringComparison.Ordinal) + words[length - 1].Length)..]
                    .TrimStart('.', ',', ' ').Trim();
                return (ml, rest);
            }
            return null;
        }

        /// <summary>True for a weight named in free text: "oz", "lb", "pounds", "g"…</summary>
        public static bool IsWeight(string? unit) =>
            (unit ?? string.Empty).Trim().ToLowerInvariant().TrimEnd('.') is "g" or "gram" or "grams" or "kg" or "oz" or "ounce" or "ounces"
                or "lb" or "lbs" or "pound" or "pounds";

        /// <summary>Volume units for a food of this density (grams per millilitre).</summary>
        public static IEnumerable<Measure> VolumesFor(decimal gramsPerMilliliter) =>
            Volumes.Select(x => new Measure(x.Name, x.Milliliters * gramsPerMilliliter, MeasureKind.Volume));

        /// <summary>
        /// "cup" → "cups", "large egg" → "large eggs" for more than one. Labels with numbers, commas or brackets
        /// ("cup, chopped", "1 slice (28 g)") and words already ending in s stay as they are.
        /// </summary>
        public static string Plural(string name, decimal quantity)
        {
            // "egg (whole without shell)" → "eggs (whole without shell)"
            var bracket = name.IndexOf(" (", StringComparison.Ordinal);
            if (bracket > 0 && name.EndsWith(')')) return Plural(name[..bracket], quantity) + name[bracket..];
            if (quantity <= 1 || name.Any(char.IsDigit) || name.IndexOfAny(new[] { ',', '(', ')', '/' }) >= 0) return name;
            if (!char.IsLetter(name[^1]) || (name.EndsWith('s') && !name.EndsWith("ss"))) return name;
            return name.EndsWith("ch") || name.EndsWith("sh") || name.EndsWith("ss") || name.EndsWith('x') ? name + "es" : name + "s";
        }

        /// <summary>Common fractions as fractions (½, ⅓, ¼, ¾, ⅔), otherwise up to two decimals.</summary>
        public static string FormatQuantity(decimal quantity)
        {
            var whole = Math.Floor(quantity);
            var fraction = quantity - whole;
            var symbol = Math.Round(fraction, 3) switch
            {
                0.5m => "½",
                0.25m => "¼",
                0.75m => "¾",
                0.333m => "⅓",
                0.667m => "⅔",
                _ => null,
            };
            if (symbol != null) return whole == 0 ? symbol : $"{whole.ToString(CultureInfo.CurrentCulture)}{symbol}";
            return Math.Round(quantity, 2).ToString("0.##", CultureInfo.CurrentCulture);
        }

        /// <summary>Finds a unit by name (case doesn't matter).</summary>
        public static Measure? Find(this IEnumerable<Measure> measures, string? name) =>
            measures.FirstOrDefault(x => string.Equals(x.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
