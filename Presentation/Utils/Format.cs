using System.Globalization;

namespace Presentation.Utils
{
    /// <summary>Display formatting shared by the view models (uses the current culture).</summary>
    public static class Format
    {
        public const string Missing = "–";
        /// <summary>For a target that doesn't exist on a day (before any goals were set).</summary>
        public const string NotAvailable = "N/A";

        public static string Number(decimal value) => Math.Round(value).ToString("N0", CultureInfo.CurrentCulture);
        public static string Number(double value) => Math.Round(value).ToString("N0", CultureInfo.CurrentCulture);

        public static string OneDecimal(decimal value) => value.ToString("0.0", CultureInfo.CurrentCulture);

        /// <summary>Precision that fits the size: "2,180", "15", "4.1", "0.45".</summary>
        public static string Smart(decimal value)
        {
            var abs = Math.Abs(value);
            var format = abs >= 100 ? "N0" : abs >= 10 ? "0.#" : "0.##";
            return value.ToString(format, CultureInfo.CurrentCulture);
        }

        /// <summary>A value to put back into an input field: no grouping, up to two decimals.</summary>
        public static string Input(decimal? value) =>
            value?.ToString("0.##", CultureInfo.CurrentCulture) ?? string.Empty;

        public static string Input(int? value) =>
            value?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;

        /// <summary>Signed with a typographic minus, e.g. "−1.6".</summary>
        public static string SignedOneDecimal(decimal value) =>
            (value < 0 ? "−" : "+") + Math.Abs(value).ToString("0.0", CultureInfo.CurrentCulture);

        /// <summary>Weekday plus the culture's month-day pattern, e.g. "Saturday, 28 November" / "Samstag, 28. November".</summary>
        public static string LongDate(DateTime date) =>
            date.ToString("dddd", CultureInfo.CurrentCulture) + ", " + date.ToString("M", CultureInfo.CurrentCulture);

        /// <summary>"28 Nov".</summary>
        public static string ShortDate(DateTime date) => date.ToString("d MMM", CultureInfo.CurrentCulture);

        public static string Time(DateTime date) => date.ToString("t", CultureInfo.CurrentCulture);

        /// <summary>"Today", "Yesterday" or the weekday name, counted from <paramref name="today"/>.</summary>
        public static string RelativeDay(DateTime date, DateTime today)
        {
            var days = (today.Date - date.Date).Days;
            return days switch
            {
                0 => "Today",
                1 => "Yesterday",
                _ => date.ToString("dddd", CultureInfo.CurrentCulture)
            };
        }
    }
}
