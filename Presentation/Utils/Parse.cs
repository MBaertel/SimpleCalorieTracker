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

        public static decimal? PositiveDecimal(string? text) => Decimal(text) is { } v && v > 0 ? v : null;

        public static decimal? NonNegativeDecimal(string? text) => Decimal(text) is { } v && v >= 0 ? v : null;

        public static int? PositiveInt(string? text) =>
            Decimal(text) is { } v && v > 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;

        public static int? NonNegativeInt(string? text) =>
            Decimal(text) is { } v && v >= 0 && v <= int.MaxValue && v == Math.Floor(v) ? (int)v : null;
    }
}
