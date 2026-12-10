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
        public Progression StartingOn(DateTime date) => new(date.Date, RepsPerWeek, DurationPercentPerWeek, MaxReps, MaxSets, MaxMinutes);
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
        public PlannedExercise ToPlannedExercise(DateTime startsOn) => new(Guid.NewGuid(), Name, Days)
        {
            Sets = Sets,
            Reps = Reps,
            DurationMinutes = DurationMinutes,
            EstimatedCalories = EstimatedCalories,
            ExerciseId = ExerciseId,
            IsGenerated = true,
            Progression = Progression?.StartingOn(startsOn),
        };
    }

    public sealed record GeneratedExercisePlan(IReadOnlyList<ProposedSession> Sessions, IReadOnlyList<PlanNote> Notes);

    /// <summary>
    /// Everything a plan would set, with the reasoning. Building one has no side effects,
    /// so it can be shown for review or compared with alternatives before it is applied.
    /// </summary>
    public sealed record PlanProposal(
        HealthProfile Profile,
        decimal WeightKg,
        decimal? TargetWeightKg,
        decimal? Bmi,
        decimal? TargetBmi,
        EnergyEstimate Energy,
        MacroTargets Macros,
        int StepsPerDay,
        int ActiveMinutesPerDay,
        int ActiveMinutesPerWeek,
        IReadOnlyList<ProposedSession> Sessions,
        // All notes: energy, macros and exercise plan, in that order.
        IReadOnlyList<PlanNote> Notes)
    {
        public IEnumerable<PlanNote> Warnings => Notes.Where(x => x.Kind == PlanNoteKind.Warning);

        /// <summary>The targets this plan proposes (nothing locked).</summary>
        public UserGoals ToGoals() => new()
        {
            CaloriesPerDay = Energy.TargetKcal,
            ProteinGrams = Macros.ProteinGrams,
            CarbsGrams = Macros.CarbsGrams,
            FatGrams = Macros.FatGrams,
            StepsPerDay = StepsPerDay,
            ActiveMinutesPerDay = ActiveMinutesPerDay,
            ActiveMinutesPerWeek = ActiveMinutesPerWeek,
        };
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
