using Presentation.Utils;
using Domain.Tracking;

namespace Presentation.ViewModels
{
    /// <summary>Value for a <see cref="Controls.MeterRow"/>: "Value Target" plus progress 0..1.</summary>
    public sealed record MeterItem(string Value, string Target, double Progress)
    {
        /// <summary>The day has no target at all: "62 / N/A g".</summary>
        public static MeterItem WithoutTarget(decimal value, string unit) =>
            new(Format.Number(value), $" / {Format.NotAvailable} {unit}", 0);

        public static MeterItem Of(decimal value, decimal? target, string unit)
        {
            if (target is not { } t || t <= 0)
                return new MeterItem(Format.Number(value), $" {unit}", 0);
            return new MeterItem(Format.Number(value), $" / {Format.Number(t)} {unit}", Math.Min((double)(value / t), 1));
        }
    }

    public enum EntryKind
    {
        Intake,
        Exercise,
        Weight,
        Supplement
    }

    /// <summary>One row of the Home food log.</summary>
    public sealed record EntryItem(string Title, string Subtitle, string ValueText, EntryKind Kind, bool ShowDivider, TimeSeriesEntry Entry)
    {
        public bool IsExercise => Kind == EntryKind.Exercise;
    }

    /// <summary>A planned exercise session on the Home day view.</summary>
    public sealed record PlannedSessionItem(PlannedExercise Exercise, string Name, string Detail, bool IsDone, bool ShowDivider)
    {
        public bool IsOpen => !IsDone;
    }

    /// <summary>A food or meal in a list (search results, Food tab).</summary>
    public sealed record ConsumableItem(
        Guid Id,
        string Name,
        bool IsMeal,
        string Subtitle,
        string CaloriesText,
        string CaloriesUnit,
        double ProteinShare,
        double CarbsShare,
        double FatShare,
        bool ShowDivider,
        string? Badge = null)
    {
        public string BadgeText => Badge ?? (IsMeal ? "Meal" : "Food");
    }

    /// <summary>A recently logged consumable that can be added again with the same amount.</summary>
    public sealed record RecentItem(Guid ConsumableId, string Name, bool IsMeal, decimal Amount, string Subtitle);
}
