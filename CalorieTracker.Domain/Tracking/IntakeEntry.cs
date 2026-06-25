using CalorieTracker.Domain.Foods;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalorieTracker.Domain.Tracking;

public class IntakeEntry : TimeSeriesEntry
{
    public Guid?    ConsumableId     { get; set; }
    public decimal? AmountGrams      { get; set; }
    public decimal? CaloriesConsumed { get; set; }
}
