namespace ApplicationServices.DailySummary
{
    public interface IDailySummaryService
    {
        Task<DailySummary> GetDailySummaryAsync(DateTime date);

        /// <summary>One summary per day from <paramref name="start"/> to <paramref name="end"/> (inclusive), loaded in one go.</summary>
        Task<IReadOnlyList<DailySummary>> GetDailySummariesAsync(DateTime start, DateTime end);

        Task<WeekActivity> GetWeekActivityAsync(DateTime date);
    }
}
