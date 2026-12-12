using Domain.Tracking;
using Domain.Types;

namespace ApplicationServices.DailySummary
{
    /// <summary>Intake of one micronutrient on a day, measured against its reference amount.</summary>
    /// <param name="Coverage">
    /// Share (0..1) of the day's calories that came from foods with data for this nutrient.
    /// Low coverage means the amount is probably an underestimate.
    /// </param>
    public sealed record MicronutrientStatus(MicronutrientInfo Info, decimal Amount, double Coverage)
    {
        public bool HasData => Coverage > 0 || Amount > 0;
        public double Progress => Info.ReferenceAmount > 0 ? (double)(Amount / Info.ReferenceAmount) : 0;
        public bool IsOverLimit => Info.IsUpperLimit && Amount > Info.ReferenceAmount;
    }

    public class DailySummary
    {
        public DateTime Date { get; init; }
        /// <summary>The targets that applied on this day; null when the day has none (before goals were set).</summary>
        public DailyGoal? Target { get; init; }
        public bool HasTarget => Target != null;

        /// <summary>Everything eaten (macros and known micronutrients from food and supplements).</summary>
        public Nutrition Consumed { get; init; }
        public decimal CaloriesBurned { get; init; }
        /// <summary>True if at least one entry carried macros (quick-kcal entries don't).</summary>
        public bool HasMacroData { get; init; }
        public int IntakeCount { get; init; }

        /// <summary>Null when no step count was recorded for the day.</summary>
        public int? Steps { get; init; }
        public int ActiveMinutes { get; init; }

        public IReadOnlyList<MicronutrientStatus> Micronutrients { get; init; } = Array.Empty<MicronutrientStatus>();

        public int CaloriesConsumed => (int)Math.Round(Consumed.Calories);
        /// <summary>Null when the day has no targets or calories were tracked without one.</summary>
        public int? CalorieTarget => Target?.CalorieTarget is { } t ? (int)Math.Round(t) : null;
        public int NetCalories => CaloriesConsumed - (int)Math.Round(CaloriesBurned);
    }

    /// <summary>Active minutes in the week containing a day, against the weekly goal (null when the day has no targets).</summary>
    public sealed record WeekActivity(DateTime WeekStart, int Minutes, int? Goal);
}
