using Domain.Types;

namespace Domain.Foods
{
    public abstract class Consumable
    {
        public Guid Id { get; protected set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public string ImageUri { get; protected set; }

        protected Consumable(Guid id, string name, string? description, string imageUri)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));

            Id = id;
            Name = name.Trim();
            Description = description;
            ImageUri = imageUri ?? string.Empty;
        }

        /// <summary>Nutrition of <paramref name="grams"/> of this consumable.</summary>
        public abstract Nutrition GetNutrition(decimal grams);

        /// <summary>A sensible amount to suggest when logging (a serving or a portion), if one is known.</summary>
        public abstract decimal? DefaultAmountGrams { get; }

        /// <summary>The units an amount can be given in, most specific first (servings, portions, package, then weights and volumes).</summary>
        public virtual IReadOnlyList<Measure> Measures => Foods.Measures.Weights;
    }
}
