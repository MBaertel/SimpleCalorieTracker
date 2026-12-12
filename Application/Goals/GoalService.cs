using ApplicationLibrary.Persistence.Goals;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using Domain.Tracking;

namespace ApplicationLibrary.Goals
{
    /// <summary>
    /// The current goals plus their history: every change applies from the day it is made, so earlier days
    /// keep the targets they had. Per-weekday targets (weekly schedules) can plug in here later.
    /// </summary>
    public class GoalService : IGoalService
    {
        private readonly IGoalRepository _repository;
        private readonly IEventBus? _eventBus;
        private readonly TimeProvider _clock;

        public GoalService(IGoalRepository repository, IEventBus? eventBus = null, TimeProvider? clock = null)
        {
            _repository = repository;
            _eventBus = eventBus;
            _clock = clock ?? TimeProvider.System;
        }

        private DateTime Today => _clock.GetLocalNow().Date;

        public async Task<UserGoals> GetGoalsAsync() =>
            await _repository.Get() ?? UserGoals.Untargeted;

        public async Task SaveGoalsAsync(UserGoals goals)
        {
            if (goals.HasTarget(GoalTargets.Calories) && goals.CaloriesPerDay <= 0) throw new ArgumentOutOfRangeException(nameof(goals), "The calorie goal must be positive.");
            if (goals.ProteinGrams < 0 || goals.CarbsGrams < 0 || goals.FatGrams < 0 ||
                goals.StepsPerDay < 0 || goals.ActiveMinutesPerDay < 0 || goals.ActiveMinutesPerWeek < 0)
                throw new ArgumentOutOfRangeException(nameof(goals), "Goals can't be negative.");

            if (!await _repository.Save(goals, Today))
                throw new InvalidOperationException("The goals could not be saved.");
        }

        public async Task<UserGoals> OverrideAsync(GoalTargets target, decimal value, ChangeSource source = ChangeSource.Manual)
        {
            if (!UserGoals.Each.Contains(target)) throw new ArgumentOutOfRangeException(nameof(target), target, "Pass a single target.");

            var goals = await GetGoalsAsync();
            goals.Set(target, value);
            goals.WithoutTarget &= ~target;
            goals.LockedTargets |= target;
            await SaveGoalsAsync(goals);
            if (_eventBus != null) await _eventBus.PublishAsync(new GoalsChanged(goals, source));
            return goals;
        }

        public async Task<UserGoals> RemoveTargetAsync(GoalTargets targets, ChangeSource source = ChangeSource.Manual)
        {
            if (targets == GoalTargets.None || (targets & ~GoalTargets.All) != 0)
                throw new ArgumentOutOfRangeException(nameof(targets), targets, "Pass one or more targets.");

            var goals = await GetGoalsAsync();
            goals.WithoutTarget |= targets;
            goals.LockedTargets |= targets;
            await SaveGoalsAsync(goals);
            if (_eventBus != null) await _eventBus.PublishAsync(new GoalsChanged(goals, source));
            return goals;
        }

        public async Task EnsureStartedAsync()
        {
            if ((await _repository.GetHistory()).Count > 0) return;
            await SaveGoalsAsync(await GetGoalsAsync());
        }

        public async Task<GoalHistory> GetHistoryAsync() => new(await _repository.GetHistory());

        public async Task<DailyGoal?> GetTargetAsync(DateTime day) =>
            (await GetHistoryAsync()).ForDay(day);
    }
}
