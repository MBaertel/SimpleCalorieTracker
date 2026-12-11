namespace Presentation.Utils
{
    /// <summary>
    /// Local date and time from the injected clock. View models read the time only through these,
    /// so they agree with the services (which use the same clock) and tests can fix the date.
    /// </summary>
    public static class ClockExtensions
    {
        public static DateTime Now(this TimeProvider clock) => clock.GetLocalNow().DateTime;

        public static DateTime Today(this TimeProvider clock) => clock.GetLocalNow().Date;
    }
}
