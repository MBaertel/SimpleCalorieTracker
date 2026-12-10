using Domain.Types;

namespace Domain.Foods
{
    /// <summary>
    /// Something taken in doses rather than grams (a tablet, a capsule, a scoop), contributing micronutrients.
    /// </summary>
    public class Supplement
    {
        public Guid Id { get; }
        public string Name { get; set; }
        /// <summary>What one dose is called: "tablet", "capsule", "5 ml".</summary>
        public string DoseLabel { get; set; }
        public MicronutrientAmounts PerDose { get; set; }

        public Supplement(Guid id, string name, string doseLabel, MicronutrientAmounts? perDose = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));

            Id = id;
            Name = name.Trim();
            DoseLabel = string.IsNullOrWhiteSpace(doseLabel) ? "dose" : doseLabel.Trim();
            PerDose = perDose ?? MicronutrientAmounts.Empty;
        }

        public MicronutrientAmounts GetMicronutrients(decimal doses) => PerDose * doses;
    }
}
