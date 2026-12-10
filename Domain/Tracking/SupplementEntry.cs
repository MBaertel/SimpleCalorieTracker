using Domain.Types;

namespace Domain.Tracking
{
    /// <summary>A supplement taken. Micronutrients are a snapshot taken when logging.</summary>
    public class SupplementEntry : TimeSeriesEntry
    {
        public Guid SupplementId { get; set; }
        public decimal Doses { get; set; } = 1;
        public MicronutrientAmounts Micronutrients { get; set; } = MicronutrientAmounts.Empty;
    }
}
