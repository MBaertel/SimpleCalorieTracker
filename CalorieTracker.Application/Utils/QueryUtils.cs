using CalorieTracker.Application.Tracking;

namespace CalorieTracker.Application.Utils;

public static class QueryUtils
{
    public static GetDailySummaryQuery CreateDailySummaryQuery(DateTime? inputDate = null)
    {
        var date = inputDate ?? DateTime.Today;
        return new GetDailySummaryQuery(DateOnly.FromDateTime(date));
    }
}
