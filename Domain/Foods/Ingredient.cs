namespace Domain.Foods
{
    public class Ingredient
    {
        private decimal _grams;

        public Consumable Consumable { get; set; }

        /// <summary>The weight that counts for nutrition.</summary>
        public decimal Grams
        {
            get => _grams;
            set => _grams = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(Grams), "An ingredient must weigh more than 0 g.");
        }

        /// <summary>The amount as entered, e.g. 1.5 cup; null when it was entered in grams.</summary>
        public Amount? Amount { get; set; }

        public Ingredient(Consumable consumable, decimal grams, Amount? amount = null)
        {
            Consumable = consumable ?? throw new ArgumentNullException(nameof(consumable));
            Grams = grams;
            Amount = amount is { Unit: Measures.GramsName } ? null : amount;
        }

        /// <summary>"1½ cups" (and the grams elsewhere), or "150 g".</summary>
        public string AmountText => Amount is { } amount
            ? (Consumable.Measures.Find(amount.Unit) ?? new Measure(amount.Unit, Grams / amount.Quantity, MeasureKind.Count)).Format(amount.Quantity)
            : Measures.Gram.Format(Grams);
    }
}
