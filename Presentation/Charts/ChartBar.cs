namespace Presentation.Charts
{
    public enum BarState
    {
        WithinTarget,
        OverTarget,
        /// <summary>Not final yet (e.g. today), or nothing to compare with.</summary>
        Pending
    }

    public sealed record ChartBar(double Value, BarState State);
}
