namespace Domain.Tracking
{
    /// <summary>Targets for one specific day.</summary>
    public class DailyGoal
    {
        public DateTime Date { get; set; }
        /// <summary>Null when calories are tracked without a target.</summary>
        public decimal? CalorieTarget { get; set; }
        public decimal? ProteinGrams { get; set; }
        public decimal? CarbsGrams { get; set; }
        public decimal? FatGrams { get; set; }
        public int? Steps { get; set; }
        public int? ActiveMinutes { get; set; }

        public DailyGoal(DateTime date, decimal? calorieTarget)
        {
            Date = date;
            CalorieTarget = calorieTarget;
        }
    }
}
