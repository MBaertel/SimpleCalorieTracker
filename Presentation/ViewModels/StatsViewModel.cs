using Presentation.Utils;
using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationServices.DailySummary;
using ApplicationServices.Utils;
using Domain.Tracking;
using System.Globalization;

using Presentation.Charts;

namespace Presentation.ViewModels
{
    public sealed class StatsViewModel : ViewModelBase, IActivatable
    {
        private const int Week = 0, Month = 1, Year = 2;

        private const int ProjectionDays = 30;

        private readonly ITrackingQueries _trackingQueries;
        private readonly IDailySummaryService _summaries;
        private readonly IExercisePlanService _plan;
        private readonly TimeProvider _clock;
        private int _selectedPeriod = Month;

        public StatsViewModel(ITrackingQueries trackingQueries, IDailySummaryService summaries, IExercisePlanService plan, TimeProvider clock)
        {
            _clock = clock;
            _trackingQueries = trackingQueries;
            _summaries = summaries;
            _plan = plan;
        }

        public IList<string> Periods { get; } = new[] { "Week", "Month", "Year" };

        public int SelectedPeriod
        {
            get => _selectedPeriod;
            set
            {
                if (SetProperty(ref _selectedPeriod, value))
                    _ = ActivateAsync();
            }
        }

        // Weight
        public bool HasWeight { get; private set; }
        public string WeightText { get; private set; } = Format.Missing;
        public string WeightDeltaText { get; private set; } = string.Empty;
        public IReadOnlyList<double>? WeightValues { get; private set; }
        public string WeightStartLabel { get; private set; } = string.Empty;
        public string WeightEndLabel { get; private set; } = string.Empty;
        public string ProjectionText { get; private set; } = string.Empty;
        public bool HasProjection => !string.IsNullOrEmpty(ProjectionText);

        // Intake
        public bool HasIntake { get; private set; }
        public string AverageIntakeText { get; private set; } = Format.Missing;
        public IReadOnlyList<ChartBar>? IntakeBars { get; private set; }
        public double IntakeTarget { get; private set; }
        public string TargetLegend { get; private set; } = string.Empty;

        // Goals: finished days (or planned sessions up to today) that reached the target.
        public string GoalsTitle { get; private set; } = "Goals reached";
        public MeterItem CalorieGoal { get; private set; } = new(Format.Missing, " of 0 days", 0);
        public MeterItem ProteinGoal { get; private set; } = new(Format.Missing, " of 0 days", 0);
        public MeterItem StepsGoal { get; private set; } = new(Format.Missing, " of 0 days", 0);
        public MeterItem ExerciseGoal { get; private set; } = new(Format.Missing, " of 0 sessions", 0);

        public async Task ActivateAsync()
        {
            var period = SelectedPeriod;
            var today = _clock.Today();
            var start = period switch
            {
                Week => today.AddDays(-6),
                Month => today.AddDays(-29),
                _ => new DateTime(today.Year, today.Month, 1).AddMonths(-11)
            };

            var entries = await _trackingQueries.GetEntries(start, today.EndOfDay());
            var summaries = await _summaries.GetDailySummariesAsync(start, today);
            var adherence = await _plan.GetAdherenceAsync(start, today);
            if (period != SelectedPeriod) return;

            var days = summaries
                .Select(x => new DayTotal(x.Date, x.Consumed.Calories, x.Target?.CalorieTarget, x))
                .ToList();

            BuildWeight(entries.OfType<WeightEntry>().OrderBy(x => x.Timestamp).ToList(), today);
            BuildIntake(days, period, today);
            BuildGoals(days, period, today, adherence);

            OnPropertiesChanged(
                nameof(HasWeight), nameof(WeightText), nameof(WeightDeltaText), nameof(WeightValues),
                nameof(WeightStartLabel), nameof(WeightEndLabel), nameof(ProjectionText), nameof(HasProjection),
                nameof(HasIntake), nameof(AverageIntakeText), nameof(IntakeBars), nameof(IntakeTarget), nameof(TargetLegend),
                nameof(GoalsTitle), nameof(CalorieGoal), nameof(ProteinGoal), nameof(StepsGoal), nameof(ExerciseGoal));
        }

        private void BuildWeight(IReadOnlyList<WeightEntry> weights, DateTime today)
        {
            HasWeight = weights.Count > 0;
            ProjectionText = string.Empty;
            if (!HasWeight)
            {
                WeightText = Format.Missing;
                WeightValues = null;
                return;
            }

            var first = weights[0];
            var last = weights[^1];
            WeightText = Format.OneDecimal(last.WeightKg);
            WeightDeltaText = $"{Format.SignedOneDecimal(last.WeightKg - first.WeightKg)} kg";
            WeightValues = weights.Select(x => (double)x.WeightKg).ToList();
            WeightStartLabel = Format.ShortDate(first.Timestamp);
            WeightEndLabel = last.Timestamp.Date == today ? "Today" : Format.ShortDate(last.Timestamp);

            if (Project(weights, today.AddDays(ProjectionDays)) is { } projected)
                ProjectionText = $"Projected {Format.OneDecimal(projected)} kg · {Format.ShortDate(today.AddDays(ProjectionDays))}";
        }

        /// <summary>
        /// Least-squares trend through the weigh-ins, extended to <paramref name="date"/>.
        /// Needs at least three weigh-ins spread over a week, otherwise the trend is noise.
        /// </summary>
        private static decimal? Project(IReadOnlyList<WeightEntry> weights, DateTime date)
        {
            var fit = Trend.Fit(weights.Select(w => (w.Timestamp, w.WeightKg)));
            if (fit == null) return null;
            var projected = fit.ValueAt(date);
            return projected > 0 ? (decimal)Math.Round(projected, 1) : null;
        }

        private void BuildIntake(IReadOnlyList<DayTotal> days, int period, DateTime today)
        {
            var logged = days.Where(x => x.Intake > 0).ToList();
            HasIntake = logged.Count > 0;
            AverageIntakeText = HasIntake ? Format.Number(logged.Average(x => x.Intake)) : Format.Missing;

            // Only days that had a target count towards the target line (none at all: no line, N/A).
            var withTarget = days.Where(x => x.Target != null).ToList();
            IntakeTarget = withTarget.Count > 0 ? (double)withTarget.Average(x => x.Target!.Value) : 0;
            TargetLegend = withTarget.Count > 0 ? $"Target {Format.Number(IntakeTarget)}" : $"Target {Format.NotAvailable}";

            if (period == Year)
            {
                // One bar per month: average intake on logged days against the average target.
                IntakeBars = days
                    .GroupBy(x => new DateTime(x.Day.Year, x.Day.Month, 1))
                    .Select(month =>
                    {
                        var monthLogged = month.Where(x => x.Intake > 0).ToList();
                        var value = monthLogged.Count > 0 ? (double)monthLogged.Average(x => x.Intake) : 0;
                        var targets = month.Where(x => x.Target != null).Select(x => x.Target!.Value).ToList();
                        var state = month.Key.Month == today.Month && month.Key.Year == today.Year || targets.Count == 0
                            ? BarState.Pending
                            : value > (double)targets.Average() ? BarState.OverTarget : BarState.WithinTarget;
                        return new ChartBar(value, state);
                    })
                    .ToList();
            }
            else
            {
                IntakeBars = days
                    .Select(x => new ChartBar(
                        (double)x.Intake,
                        // Today isn't final, and a day without a target can't be over or within it.
                        x.Day == today || x.Target == null ? BarState.Pending
                            : x.Intake > x.Target ? BarState.OverTarget : BarState.WithinTarget))
                    .ToList();
            }
        }

        private void BuildGoals(IReadOnlyList<DayTotal> days, int period, DateTime today, PlanAdherence adherence)
        {
            GoalsTitle = "Goals reached · " + period switch
            {
                Week => "last 7 days",
                Month => "last 30 days",
                _ => "last 12 months"
            };

            // Finished days with something logged and a target; reached when intake stayed within it.
            // Days before any goals were set have no target and don't count either way.
            var finished = days.Where(x => x.Day < today && x.Intake > 0 && x.Target != null).ToList();
            var reached = finished.Count(x => x.Intake <= x.Target);
            CalorieGoal = Count(reached, finished.Count, "days");

            // Protein: finished days with macro data where protein reached the target.
            var withMacros = finished.Where(x => x.Summary.HasMacroData && x.Summary.Target?.ProteinGrams > 0).ToList();
            ProteinGoal = Count(withMacros.Count(x => x.Summary.Consumed.Protein >= x.Summary.Target!.ProteinGrams), withMacros.Count, "days");

            // Steps: finished days with a step count.
            var withSteps = days.Where(x => x.Day < today && x.Summary.Steps != null && x.Summary.Target?.Steps > 0).ToList();
            StepsGoal = Count(withSteps.Count(x => x.Summary.Steps >= x.Summary.Target!.Steps), withSteps.Count, "days");

            ExerciseGoal = Count(adherence.Done, adherence.Planned, "sessions");
        }

        private static MeterItem Count(int reached, int total, string unit) => new(
            reached.ToString(CultureInfo.CurrentCulture),
            $" of {total} {unit}",
            total == 0 ? 0 : (double)reached / total);

        /// <param name="Target">The day's calorie target; null when the day had none.</param>
        private sealed record DayTotal(DateTime Day, decimal Intake, decimal? Target, DailySummary Summary);
    }
}
