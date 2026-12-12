using System.Globalization;

namespace Presentation.Utils
{
    /// <summary>Lenient parsing of numbers typed by the user (current culture, also accepting '.' as decimal point).</summary>
    public static class Parse
    {
        public static decimal? Decimal(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();

            var format = CultureInfo.CurrentCulture.NumberFormat;
            // .NET accepts a group separator anywhere ("1,5" is 15 in English, "72.5" is 725 in German).
            // Only treat it as a thousands separator when it really groups thousands; otherwise it was
            // meant as the decimal point ("1.5" typed on a German layout, or "1,5" on an English one).
            if (HasValidGrouping(text, format) &&
                decimal.TryParse(text, NumberStyles.Number, format, out var value))
                return value;

            var swapped = text.Replace(',', '.');
            return swapped.Count(c => c == '.') <= 1 &&
                   decimal.TryParse(swapped, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                       CultureInfo.InvariantCulture, out value)
                ? value
                : null;
        }

        /// <summary>
        /// True when the culture's group separator is absent, or used as real thousands grouping:
        /// "1,234", "12,345,678.9" (English), "1.234,5" (German).
        /// </summary>
        private static bool HasValidGrouping(string text, NumberFormatInfo format)
        {
            var group = format.NumberGroupSeparator;
            if (string.IsNullOrEmpty(group) || !text.Contains(group)) return true;

            var integerPart = text.Split(format.NumberDecimalSeparator)[0].TrimStart('-', '+', ' ');
            var parts = integerPart.Split(group);
            return parts[0].Length is >= 1 and <= 3 && parts.Skip(1).All(x => x.Length == 3 && x.All(char.IsDigit));
        }

        /// <summary>
        /// An amount as people write it in recipes: "2", "1.5", "1,5", "1/2", "1 1/2", "½", "1½". Null unless more than 0.
        /// </summary>
        public static decimal? Quantity(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();

            decimal whole = 0;
            var fraction = 0m;
            var symbol = text[^1] switch { '½' => 0.5m, '¼' => 0.25m, '¾' => 0.75m, '⅓' => 1m / 3, '⅔' => 2m / 3, '⅛' => 0.125m, _ => 0m };
            if (symbol > 0)
            {
                fraction = symbol;
                text = text[..^1].Trim();
                if (text.Length == 0) return fraction;
            }
            else if (text.Contains('/'))
            {
                var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 2) return null;
                var ratio = parts[^1].Split('/');
                if (ratio.Length != 2 || Decimal(ratio[0]) is not { } top || Decimal(ratio[1]) is not { } bottom || bottom <= 0 || top < 0) return null;
                fraction = top / bottom;
                if (parts.Length == 1) return fraction > 0 ? fraction : null;
                text = parts[0];
            }

            if (Decimal(text) is not { } number || number < 0) return null;
            whole = number;
            var total = whole + fraction;
            return total > 0 ? total : null;
        }

        public static decimal? PositiveDecimal(string? text) => Decimal(text) is { } v && v > 0 ? v : null;

        public static decimal? NonNegativeDecimal(string? text) => Decimal(text) is { } v && v >= 0 ? v : null;

        public static int? PositiveInt(string? text) =>
            Decimal(text) is { } v && v > 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;

        public static int? NonNegativeInt(string? text) =>
            Decimal(text) is { } v && v >= 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;
    }
}
