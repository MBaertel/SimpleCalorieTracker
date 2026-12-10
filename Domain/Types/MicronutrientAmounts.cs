using System.Collections.Immutable;

namespace Domain.Types
{
    /// <summary>
    /// Known micronutrient amounts, each in its nutrient's unit (see <see cref="MicronutrientInfo"/>).
    /// A missing nutrient means "no data", not zero. Immutable.
    /// </summary>
    public sealed class MicronutrientAmounts : IEquatable<MicronutrientAmounts>
    {
        public static MicronutrientAmounts Empty { get; } = new(ImmutableDictionary<Micronutrient, decimal>.Empty);

        private readonly ImmutableDictionary<Micronutrient, decimal> _values;

        private MicronutrientAmounts(ImmutableDictionary<Micronutrient, decimal> values)
        {
            _values = values;
        }

        public static MicronutrientAmounts From(IEnumerable<KeyValuePair<Micronutrient, decimal>> values)
        {
            var builder = ImmutableDictionary.CreateBuilder<Micronutrient, decimal>();
            foreach (var (nutrient, amount) in values)
            {
                if (amount < 0) throw new ArgumentOutOfRangeException(nameof(values), $"{nutrient} amount can't be negative.");
                builder[nutrient] = amount;
            }
            return builder.Count == 0 ? Empty : new MicronutrientAmounts(builder.ToImmutable());
        }

        public IReadOnlyDictionary<Micronutrient, decimal> Values => _values;
        public bool IsEmpty => _values.Count == 0;
        public bool Has(Micronutrient nutrient) => _values.ContainsKey(nutrient);
        public decimal? Get(Micronutrient nutrient) => _values.TryGetValue(nutrient, out var v) ? v : null;

        public MicronutrientAmounts With(Micronutrient nutrient, decimal amount) =>
            From(_values.SetItem(nutrient, amount));

        /// <summary>Union: nutrients known on either side are added; unknown stays unknown.</summary>
        public static MicronutrientAmounts operator +(MicronutrientAmounts? a, MicronutrientAmounts? b)
        {
            a ??= Empty;
            b ??= Empty;
            if (a.IsEmpty) return b;
            if (b.IsEmpty) return a;

            var builder = a._values.ToBuilder();
            foreach (var (nutrient, amount) in b._values)
                builder[nutrient] = builder.TryGetValue(nutrient, out var existing) ? existing + amount : amount;
            return new MicronutrientAmounts(builder.ToImmutable());
        }

        public static MicronutrientAmounts operator *(MicronutrientAmounts? a, decimal factor)
        {
            if (a == null || a.IsEmpty) return Empty;
            return new MicronutrientAmounts(a._values.ToImmutableDictionary(x => x.Key, x => x.Value * factor));
        }

        public bool Equals(MicronutrientAmounts? other) =>
            other != null && _values.Count == other._values.Count &&
            _values.All(x => other._values.TryGetValue(x.Key, out var v) && v == x.Value);

        public override bool Equals(object? obj) => Equals(obj as MicronutrientAmounts);

        public override int GetHashCode() =>
            _values.OrderBy(x => x.Key).Aggregate(0, (hash, x) => HashCode.Combine(hash, x.Key, x.Value));
    }
}
