using System.Globalization;

namespace App.Utils
{
    /// <summary>Lenient parsing of numbers typed by the user (current culture, also accepting '.' as decimal point).</summary>
    public static class Parse
    {
        public static decimal? Decimal(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();

            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value)) return value;
            // "1.5" typed on a German keyboard layout, or "1,5" on an English one.
            var swapped = text.Replace(',', '.');
            return decimal.TryParse(swapped, NumberStyles.Number, CultureInfo.InvariantCulture, out value) ? value : null;
        }

        public static decimal? PositiveDecimal(string? text) => Decimal(text) is { } v && v > 0 ? v : null;

        public static decimal? NonNegativeDecimal(string? text) => Decimal(text) is { } v && v >= 0 ? v : null;

        public static int? PositiveInt(string? text) =>
            Decimal(text) is { } v && v > 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;

        public static int? NonNegativeInt(string? text) =>
            Decimal(text) is { } v && v >= 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;
    }
}
