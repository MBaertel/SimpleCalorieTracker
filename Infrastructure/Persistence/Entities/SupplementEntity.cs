using Domain.Foods;
using Domain.Types;

namespace Infrastructure.Persistence.Entities
{
    internal class SupplementEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DoseLabel { get; set; } = string.Empty;
        public MicronutrientAmounts PerDose { get; set; } = MicronutrientAmounts.Empty;

        public Supplement ToDomain() => new(Id, Name, DoseLabel, PerDose);

        public void CopyFrom(Supplement supplement)
        {
            Id = supplement.Id;
            Name = supplement.Name;
            DoseLabel = supplement.DoseLabel;
            PerDose = supplement.PerDose;
        }
    }
}
