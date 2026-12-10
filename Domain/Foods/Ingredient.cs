namespace Domain.Foods
{
    public class Ingredient
    {
        private decimal _grams;

        public Consumable Consumable { get; set; }

        public decimal Grams
        {
            get => _grams;
            set => _grams = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(Grams), "An ingredient must weigh more than 0 g.");
        }

        public Ingredient(Consumable consumable, decimal grams)
        {
            Consumable = consumable ?? throw new ArgumentNullException(nameof(consumable));
            Grams = grams;
        }
    }
}
