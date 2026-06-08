namespace CalorieTracker.Application.Utils;

public static class DateTimeUtils
{
    public static DateTime StartOfDay(this DateTime date)
    {
        var dateOnly = DateOnly.FromDateTime(date);
        return new DateTime(dateOnly, TimeOnly.MinValue);
    }

    public static DateTime EndOfDay(this DateTime date)
    {
        var dateOnly = DateOnly.FromDateTime(date);
        return new DateTime(dateOnly, TimeOnly.MaxValue);
    }
}
