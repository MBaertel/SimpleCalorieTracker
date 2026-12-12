using ApplicationLibrary.Goals;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationServices.Utils;
using Domain.Tracking;
using Domain.Types;
using System.Globalization;

namespace ApplicationServices.DailySummary
{
    public class DailySummaryService : IDailySummaryService
    {
        private readonly ITrackingQueries _trackingQueries;
        private readonly IGoalService _goals;

        public DailySummaryService(ITrackingQueries trackingQueries, IGoalService goals)
        {
            _trackingQueries = trackingQueries;
            _goals = goals;
        }

        public async Task<DailySummary> GetDailySummaryAsync(DateTime date) =>
            (await GetDailySummariesAsync(date, date))[0];

        public async Task<IReadOnlyList<DailySummary>> GetDailySummariesAsync(DateTime start, DateTime end)
        {
            if (end.Date < start.Date) throw new ArgumentException("The range ends before it starts.", nameof(end));

            var history = await _goals.GetHistoryAsync();
            var entries = await _trackingQueries.GetEntries(start.StartOfDay(), end.EndOfDay());
            var byDay = entries.ToLookup(x => x.Timestamp.Date);

            var result = new List<DailySummary>();
            for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
                result.Add(Summarize(day, history.ForDay(day), byDay[day].ToList()));
            return result;
        }

        public async Task<WeekActivity> GetWeekActivityAsync(DateTime date)
        {
            var firstDay = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            var weekStart = date.Date.AddDays(-(((int)date.DayOfWeek - (int)firstDay + 7) % 7));
            var entries = await _trackingQueries.GetEntries(weekStart, weekStart.AddDays(6).EndOfDay());
            // The weekly goal as it was on the day being looked at.
            var goals = (await _goals.GetHistoryAsync()).On(date);

            var minutes = entries.OfType<ExcersizeEntry>().Sum(x => x.DurationMinutes ?? 0);
            return new WeekActivity(weekStart, minutes, goals?.HasTarget(GoalTargets.ActiveMinutesPerWeek) == true ? goals.ActiveMinutesPerWeek : null);
        }

        private static DailySummary Summarize(DateTime day, DailyGoal? target, IReadOnlyList<TimeSeriesEntry> entries)
        {
            var intake = entries.OfType<IntakeEntry>().ToList();
            var supplements = entries.OfType<SupplementEntry>().ToList();

            var consumed = intake.Aggregate(new Nutrition(), (total, x) => total + WithDerivedSodium(x));
            var supplementMicros = supplements.Aggregate(MicronutrientAmounts.Empty, (total, x) => total + x.Micronutrients);
            consumed.Micronutrients = consumed.Micronutrients + supplementMicros;

            return new DailySummary
            {
                Date = day,
                Target = target,
                Consumed = consumed,
                CaloriesBurned = entries.OfType<ExcersizeEntry>().Sum(x => x.CaloriesBurned),
                HasMacroData = intake.Any(x => x.HasMacros),
                IntakeCount = intake.Count,
                Steps = entries.OfType<StepsEntry>().OrderBy(x => x.Timestamp).LastOrDefault()?.Steps,
                ActiveMinutes = entries.OfType<ExcersizeEntry>().Sum(x => x.DurationMinutes ?? 0),
                Micronutrients = MicronutrientStatuses(intake, supplements, consumed.Micronutrients),
            };
        }

        private static IReadOnlyList<MicronutrientStatus> MicronutrientStatuses(
            IReadOnlyList<IntakeEntry> intake, IReadOnlyList<SupplementEntry> supplements, MicronutrientAmounts totals)
        {
            var totalCalories = intake.Sum(x => x.CaloriesConsumed ?? 0);

            return Micronutrients.All.Select(info =>
            {
                var amount = totals.Get(info.Nutrient) ?? 0;
                double coverage;
                if (totalCalories > 0)
                {
                    var covered = intake.Where(x => WithDerivedSodium(x).Micronutrients.Has(info.Nutrient))
                        .Sum(x => x.CaloriesConsumed ?? 0);
                    coverage = (double)(covered / totalCalories);
                }
                else
                {
                    // Only supplements (or nothing) logged: there is no food intake to cover.
                    coverage = supplements.Any(x => x.Micronutrients.Has(info.Nutrient)) ? 1 : 0;
                }
                return new MicronutrientStatus(info, amount, coverage);
            }).ToList();
        }

        /// <summary>Most foods list salt but not sodium; derive sodium from salt when it is missing.</summary>
        private static Nutrition WithDerivedSodium(IntakeEntry entry)
        {
            var nutrition = entry.GetNutrition();
            if (entry.Salt is { } salt && !nutrition.Micronutrients.Has(Micronutrient.Sodium))
                nutrition.Micronutrients = nutrition.Micronutrients.With(Micronutrient.Sodium, Micronutrients.SodiumMgFromSaltGrams(salt));
            return nutrition;
        }
    }
}
