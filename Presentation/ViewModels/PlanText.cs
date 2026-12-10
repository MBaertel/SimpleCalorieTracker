using Presentation.Utils;
using Domain.Tracking;
using System.Globalization;

namespace Presentation.ViewModels
{
    internal static class PlanText
    {
        /// <summary>"30 min · 245 kcal" or "3 × 10 @ 60 kg".</summary>
        public static string Detail(PlannedExercise exercise)
        {
            var parts = new List<string>();
            if (exercise.Sets is { } sets && exercise.Reps is { } reps)
                parts.Add(exercise.WeightKg is { } kg ? $"{sets} × {reps} @ {Format.Smart(kg)} kg" : $"{sets} × {reps}");
            else if (exercise.Sets is { } onlySets)
                parts.Add($"{onlySets} sets");
            if (exercise.DurationMinutes is { } minutes)
                parts.Add($"{minutes} min");
            if (exercise.EstimatedCalories is { } kcal && kcal > 0)
                parts.Add($"{Format.Number(kcal)} kcal");
            return parts.Count == 0 ? "No details" : string.Join(" · ", parts);
        }

        /// <summary>"Gets harder: +1 rep a week, up to 4 × 14" or "" without progression.</summary>
        public static string Progression(PlannedExercise exercise)
        {
            if (exercise.Progression is not { } p) return string.Empty;
            if (exercise.Reps != null && p.MaxReps is { } maxReps && p.RepsPerWeek > 0)
            {
                var pace = p.RepsPerWeek == 0.5m ? "+1 rep every 2 weeks" : $"+{Format.Smart(p.RepsPerWeek)} rep{(p.RepsPerWeek == 1 ? "" : "s")} a week";
                return exercise.WeightKg != null
                    ? $"Gets harder: {pace} up to {maxReps}, then more weight"
                    : $"Gets harder: {pace}, up to {p.MaxSets ?? exercise.Sets} × {maxReps}";
            }
            if (p.DurationPercentPerWeek > 0)
                return $"Gets longer: +{Format.Smart(p.DurationPercentPerWeek)} % a week" + (p.MaxMinutes is { } max ? $", up to {max} min" : string.Empty);
            return string.Empty;
        }

        /// <summary>"Mon, Wed, Fri" in week order, or "Every day".</summary>
        public static string Days(PlannedExercise exercise)
        {
            if (exercise.Days.Count == 7) return "Every day";
            var first = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            return string.Join(", ", exercise.Days
                .OrderBy(d => ((int)d - first + 7) % 7)
                .Select(d => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(d)));
        }
    }
}
