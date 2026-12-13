using ApplicationLibrary.Persistence.Exercise;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using ApplicationServices.Utils;
using Domain.Tracking;

namespace ApplicationLibrary.ExercisePlan
{
    public class ExercisePlanService : IExercisePlanService
    {
        private readonly IExercisePlanRepository _repository;
        private readonly IExercisePlanQueries _queries;
        private readonly ITrackingQueries _trackingQueries;
        private readonly ITrackingService _tracking;
        private readonly TimeProvider _clock;

        public ExercisePlanService(IExercisePlanRepository repository, IExercisePlanQueries queries,
            ITrackingQueries trackingQueries, ITrackingService tracking, TimeProvider? clock = null)
        {
            _repository = repository;
            _queries = queries;
            _trackingQueries = trackingQueries;
            _tracking = tracking;
            _clock = clock ?? TimeProvider.System;
        }

        public Task<IReadOnlyList<PlannedExercise>> GetPlanAsync() => _queries.GetAll();

        public async Task SaveAsync(PlannedExercise exercise)
        {
            if (exercise.Days.Count == 0) throw new ArgumentException("Plan the exercise on at least one day.", nameof(exercise));

            var saved = await _repository.Get(exercise.Id) == null
                ? await _repository.Add(exercise)
                : await _repository.Update(exercise);
            if (!saved) throw new InvalidOperationException("The exercise could not be saved.");
        }

        public async Task DeleteAsync(Guid id)
        {
            if (!await _repository.Delete(id)) throw new InvalidOperationException("The exercise could not be deleted.");
        }

        public async Task<IReadOnlyList<PlannedSession>> GetSessionsAsync(DateTime day)
        {
            var plan = await _queries.GetAll();
            var planned = plan.Where(x => x.IsPlannedOn(day)).ToList();
            if (planned.Count == 0) return Array.Empty<PlannedSession>();

            var done = await DoneIdsAsync(day.StartOfDay(), day.EndOfDay());
            return planned
                // This week's numbers: progression applied.
                .Select(x => new PlannedSession(x.AsOf(day), day.Date, done.Contains((day.Date, x.Id))))
                .ToList();
        }

        public async Task LogSessionAsync(PlannedExercise exercise, DateTime day, Domain.Health.SessionRating? rating = null, SessionResult? done = null)
        {
            var minutes = exercise.DurationMinutes;
            if (done != null)
            {
                var actual = done.Over(exercise);
                // Strength time follows the sets; timed sessions take the minutes done.
                minutes = exercise.Sets is { } sets && sets > 0
                    ? (minutes is { } m && actual.Sets is { } s ? (int)Math.Round((decimal)m * s / sets) : minutes)
                    : actual.Minutes ?? minutes;
                if (minutes == 0) minutes = null;
            }
            var calories = exercise.EstimatedCalories is { } kcal && exercise.DurationMinutes is { } planned && planned > 0 && minutes is { } now
                ? Math.Round(kcal * now / planned)
                : exercise.EstimatedCalories ?? 0;
            var amounts = done != null && exercise.Sets != null ? done.Over(exercise) with { Minutes = null } : null;
            await _tracking.AddExerciseEntry(exercise.Name, calories, minutes, exercise.Id, day, rating, amounts);
        }

        public async Task<PlanAdherence> GetAdherenceAsync(DateTime start, DateTime end)
        {
            var today = _clock.GetLocalNow().Date;
            var last = end.Date > today ? today : end.Date;
            if (last < start.Date) return new PlanAdherence(0, 0);

            var plan = await _queries.GetAll();
            var done = await DoneIdsAsync(start.StartOfDay(), last.EndOfDay());

            int planned = 0, completed = 0;
            for (var day = start.Date; day <= last; day = day.AddDays(1))
            {
                foreach (var exercise in plan.Where(x => x.IsPlannedOn(day)))
                {
                    planned++;
                    if (done.Contains((day, exercise.Id))) completed++;
                }
            }
            return new PlanAdherence(completed, planned);
        }

        private async Task<HashSet<(DateTime Day, Guid Id)>> DoneIdsAsync(DateTime start, DateTime end)
        {
            var entries = await _trackingQueries.GetEntries(start, end);
            return entries.OfType<ExcersizeEntry>()
                .Where(x => x.PlannedExerciseId != null)
                .Select(x => (x.Timestamp.Date, x.PlannedExerciseId!.Value))
                .ToHashSet();
        }
    }
}
