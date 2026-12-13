using Domain.Health;
using Domain.Tracking;

namespace ApplicationLibrary.HealthPlan
{
    public enum PlanNoteKind
    {
        Info,
        Warning,
    }

    /// <summary>
    /// One line of reasoning behind a plan, e.g. "BMR 1 720 kcal (Mifflin-St Jeor)".
    /// <paramref name="Code"/> is stable and machine-readable (for an assistant or tests); the message is for people.
    /// </summary>
    public sealed record PlanNote(PlanNoteKind Kind, string Code, string Message)
    {
        public static PlanNote Info(string code, string message) => new(PlanNoteKind.Info, code, message);
        public static PlanNote Warning(string code, string message) => new(PlanNoteKind.Warning, code, message);
    }

    /// <summary>An input the plan still needs (or that is implausible), with the question to ask for it.</summary>
    public sealed record MissingInput(string Field, string Question);

    public sealed record EnergyEstimate(
        decimal Bmr,
        string BmrFormula,
        decimal Tdee,
        GoalDirection Direction,
        decimal TargetKcal,
        // Expected weight change per week at the target (negative = losing).
        decimal WeeklyChangeKg,
        DateTime? EstimatedTargetDate,
        // The learned correction from the weight trend included in TargetKcal.
        decimal Adjustment,
        IReadOnlyList<PlanNote> Notes);

    public sealed record MacroTargets(decimal ProteinGrams, decimal CarbsGrams, decimal FatGrams, IReadOnlyList<PlanNote> Notes);

    /// <summary>How a proposed session gets harder; see <see cref="Progression"/>.</summary>
    public sealed record ProposedProgression(decimal RepsPerWeek, decimal DurationPercentPerWeek, int? MaxReps, int? MaxSets, int? MaxMinutes)
    {
        /// <param name="byFeedback">Check-ins move it (see <see cref="ITrainingCheckInService"/>) instead of the calendar.</param>
        public Progression StartingOn(DateTime date, bool byFeedback = false) =>
            new(date.Date, RepsPerWeek, DurationPercentPerWeek, MaxReps, MaxSets, MaxMinutes, ByFeedback: byFeedback);
    }

    /// <summary>A recurring session the plan proposes; becomes a <see cref="PlannedExercise"/> when applied.</summary>
    public sealed record ProposedSession(
        Guid? ExerciseId,
        string Name,
        ExerciseCategory Category,
        IReadOnlyList<DayOfWeek> Days,
        int? Sets,
        int? Reps,
        int? DurationMinutes,
        decimal EstimatedCalories,
        string Reason,
        ProposedProgression? Progression = null)
    {
        /// <param name="startsOn">Week one of the progression.</param>
        /// <param name="byFeedback">Progress by the user's ratings rather than by the calendar.</param>
        public PlannedExercise ToPlannedExercise(DateTime startsOn, bool byFeedback = false) => new(Guid.NewGuid(), Name, Days)
        {
            Sets = Sets,
            Reps = Reps,
            DurationMinutes = DurationMinutes,
            EstimatedCalories = EstimatedCalories,
            ExerciseId = ExerciseId,
            IsGenerated = true,
            Progression = Progression?.StartingOn(startsOn, byFeedback),
        };
    }

    public sealed record GeneratedExercisePlan(IReadOnlyList<ProposedSession> Sessions, IReadOnlyList<PlanNote> Notes);

    /// <summary>
    /// Everything a plan would set, with the reasoning. Building one has no side effects,
    /// so it can be shown for review or compared with alternatives before it is applied.
    /// </summary>
    public sealed record PlanProposal(
        HealthProfile Profile,
        // Null when no part of the plan needs it (just tracking, or only activity targets).
        decimal? WeightKg,
        decimal? TargetWeightKg,
        decimal? Bmi,
        decimal? TargetBmi,
        // Null unless the plan includes a calorie target.
        EnergyEstimate? Energy,
        MacroTargets? Macros,
        int StepsPerDay,
        int ActiveMinutesPerDay,
        int ActiveMinutesPerWeek,
        IReadOnlyList<ProposedSession> Sessions,
        // All notes: energy, macros and exercise plan, in that order.
        IReadOnlyList<PlanNote> Notes)
    {
        public IEnumerable<PlanNote> Warnings => Notes.Where(x => x.Kind == PlanNoteKind.Warning);

        public PlanParts Parts => Profile.Parts;

        /// <summary>
        /// The macros for a daily calorie target, e.g. one the user set by hand; null without a weight to base protein on.
        /// </summary>
        public MacroTargets? MacrosFor(decimal kcal) => WeightKg is { } weight
            ? MacroCalculator.Calculate(Profile, weight, kcal, Energy?.Direction ?? GoalDirection.Maintain)
            : null;

        /// <summary>Expected weight change per week (negative = losing) when eating <paramref name="kcal"/> a day; null without an energy estimate.</summary>
        public decimal? WeeklyChangeAt(decimal kcal) => Energy is { } energy
            ? Math.Round((kcal - (energy.Tdee + energy.Adjustment)) * 7m / EnergyCalculator.KcalPerKg, 2)
            : null;

        /// <summary>
        /// The targets this plan proposes (nothing locked). Targets of the parts the user left out are tracked without one.
        /// </summary>
        public UserGoals ToGoals()
        {
            var goals = new UserGoals
            {
                StepsPerDay = StepsPerDay,
                ActiveMinutesPerDay = ActiveMinutesPerDay,
                ActiveMinutesPerWeek = ActiveMinutesPerWeek,
            };
            if (Energy != null && Macros != null)
            {
                goals.CaloriesPerDay = Energy.TargetKcal;
                goals.ProteinGrams = Macros.ProteinGrams;
                goals.CarbsGrams = Macros.CarbsGrams;
                goals.FatGrams = Macros.FatGrams;
            }
            else
            {
                goals.WithoutTarget |= GoalTargets.Calories | GoalTargets.Macros;
            }
            if (!Profile.Wants(PlanParts.ActivityTargets))
                goals.WithoutTarget |= GoalTargets.Activity;
            return goals;
        }
    }

    /// <summary>How a proposal is applied.</summary>
    public sealed record PlanApplyOptions
    {
        /// <summary>Targets to set by hand (they become locked).</summary>
        public IReadOnlyDictionary<GoalTargets, decimal>? Overrides { get; init; }
        /// <summary>Locked targets to hand back to the plan before applying.</summary>
        public GoalTargets Unlock { get; init; }
        public ApplicationServices.EventRouting.Events.PlanEvents.ChangeSource Source { get; init; }
            = ApplicationServices.EventRouting.Events.PlanEvents.ChangeSource.Wizard;
        /// <summary>Replace the generated exercise sessions (sessions the user added or edited are kept).</summary>
        public bool ReplaceExercises { get; init; } = true;
    }

    /// <summary>How the plan is going.</summary>
    public sealed record PlanProgress(
        bool HasPlan,
        decimal? CurrentWeightKg,
        decimal? TargetWeightKg,
        decimal? PlannedWeeklyChangeKg,
        // From the weigh-ins of the last four weeks; null until there are enough.
        decimal? ActualWeeklyChangeKg,
        DateTime? EstimatedTargetDate,
        int SessionsDone,
        int SessionsPlanned,
        UserGoals Goals);
}
