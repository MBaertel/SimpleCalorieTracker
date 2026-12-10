using Domain.Types;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Globalization;
using System.Text.Json;

namespace Infrastructure.Persistence.Conversion
{
    /// <summary>
    /// Stores <see cref="MicronutrientAmounts"/> as a small JSON object column, e.g. {"VitaminD":"4.1","Iron":"9.8"}.
    /// Amounts are written as invariant strings so decimals round-trip exactly.
    /// </summary>
    internal static class MicronutrientAmountsConversion
    {
        public static readonly ValueConverter<MicronutrientAmounts, string> Converter = new(
            amounts => Serialize(amounts),
            json => Deserialize(json));

        public static readonly ValueComparer<MicronutrientAmounts> Comparer = new(
            (a, b) => Equals(a, b),
            amounts => amounts.GetHashCode(),
            // Immutable, so a snapshot can share the instance.
            amounts => amounts);

        private static string Serialize(MicronutrientAmounts amounts) =>
            amounts.IsEmpty
                ? "{}"
                : JsonSerializer.Serialize(amounts.Values.ToDictionary(
                    x => x.Key.ToString(),
                    x => x.Value.ToString(CultureInfo.InvariantCulture)));

        private static MicronutrientAmounts Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json == "{}") return MicronutrientAmounts.Empty;

            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
            return MicronutrientAmounts.From(raw
                // Unknown names (e.g. from a newer app version) are skipped rather than failing the whole row.
                .Where(x => Enum.TryParse<Micronutrient>(x.Key, out _))
                .Select(x => new KeyValuePair<Micronutrient, decimal>(
                    Enum.Parse<Micronutrient>(x.Key),
                    decimal.Parse(x.Value, CultureInfo.InvariantCulture))));
        }
    }
}
