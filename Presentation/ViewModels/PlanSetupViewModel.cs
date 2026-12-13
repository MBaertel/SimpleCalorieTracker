using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.TrackingService;
using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Health;
using Domain.Tracking;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>A selectable chip or option row; <see cref="Value"/> is the enum value it stands for.</summary>
    public sealed class ChipItem : ViewModelBase
    {
        private bool _isSelected;

        public ChipItem(string label, int value, string? detail = null)
        {
            Label = label;
            Value = value;
            Detail = detail ?? string.Empty;
        }

        public string Label { get; }
        public string Detail { get; }
        public bool HasDetail => Detail.Length > 0;
        public int Value { get; }
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    }

    /// <summary>An exercise on the exercises page: neutral, a favourite (picked first) or excluded (never picked).</summary>
    public sealed class ExerciseChoiceItem : ViewModelBase
    {
        private bool _isFavourite, _isExcluded;

        public ExerciseChoiceItem(ExerciseDefinition exercise, bool isExcluded)
        {
            Exercise = exercise;
            _isFavourite = exercise.IsFavourite;
            _isExcluded = isExcluded;
        }

        public ExerciseDefinition Exercise { get; }
        public string Name => Exercise.Name;
        public string Detail => PlanSetupText.Groups(Exercise.MuscleGroups)
            + (Exercise.Equipment == Equipment.None ? " · no equipment" : string.Empty)
            + (Exercise.IsIntervals ? " · intervals" : string.Empty)
            + (Exercise.IsBuiltIn ? string.Empty : " · yours");

        public bool IsFavourite { get => _isFavourite; set { if (SetProperty(ref _isFavourite, value)) OnPropertyChanged(nameof(StateText)); } }
        public bool IsExcluded { get => _isExcluded; set { if (SetProperty(ref _isExcluded, value)) OnPropertyChanged(nameof(StateText)); } }
        public bool HasState => IsFavourite || IsExcluded;
        public string StateText => IsFavourite ? "Favourite" : IsExcluded ? "Excluded" : string.Empty;

        public void Changed() => OnPropertiesChanged(nameof(HasState), nameof(StateText));
    }

    /// <summary>
    /// A target on the review step: the plan's value (none for parts of the plan the user left out),
    /// or the user's own typed in its place.
    /// </summary>
    public sealed class ReviewTarget : ViewModelBase
    {
        private readonly Action<ReviewTarget>? _changed;
        private decimal? _proposed;
        private string _text;

        public ReviewTarget(GoalTargets target, string title, string unit, decimal? proposed, string text, bool showDivider, Action<ReviewTarget>? changed = null)
        {
            Target = target;
            Title = title;
            Unit = unit;
            _proposed = proposed;
            _text = text;
            ShowDivider = showDivider;
            _changed = changed;
        }

        public GoalTargets Target { get; }
        public string Title { get; }
        public string Unit { get; }
        public bool ShowDivider { get; }

        /// <summary>The plan's value, or null for no target; changes when it depends on another target (macros on calories).</summary>
        public decimal? Proposed
        {
            get => _proposed;
            set
            {
                if (SetProperty(ref _proposed, value))
                    OnPropertiesChanged(nameof(Placeholder), nameof(ValueText), nameof(ProposedText), nameof(Value));
            }
        }

        /// <summary>What the user typed; empty uses the plan's value (or no target).</summary>
        public string Text
        {
            get => _text;
            set
            {
                if (!SetProperty(ref _text, value)) return;
                OnPropertiesChanged(nameof(Manual), nameof(IsManual), nameof(IsInvalid), nameof(ValueText), nameof(ProposedText), nameof(Value));
                _changed?.Invoke(this);
            }
        }

        public decimal? Manual => Parse.PositiveDecimal(Text) is { } v ? Math.Round(v) : null;
        public bool IsManual => Manual != null;
        /// <summary>Something is typed, but it isn't a usable number.</summary>
        public bool IsInvalid => !string.IsNullOrWhiteSpace(Text) && Manual == null;
        /// <summary>The target that will apply; null = tracked without one.</summary>
        public decimal? Value => Manual ?? Proposed;
        public string Placeholder => Proposed is { } p ? Format.Number(p) : "None";
        public string ValueText => Value is { } v ? $"{Format.Number(v)} {Unit}" : "No target";
        public string ProposedText => IsManual
            ? Proposed is { } p ? $"Yours · plan suggests {Format.Number(p)} {Unit}" : "Yours"
            : Proposed != null ? "Plan's value" : "No target · type one to set it";
    }

    public sealed record NoteItem(string Message, bool IsWarning);

    public sealed record ProposedSessionItem(string Name, string Detail, string Reason, string ProgressionText, bool ShowDivider)
    {
        public bool HasProgression => ProgressionText.Length > 0;
    }

    internal static class PlanSetupText
    {
        public static string Groups(MuscleGroups groups) =>
            groups == MuscleGroups.None
                ? "—"
                : string.Join(", ", Enum.GetValues<MuscleGroups>()
                    .Where(g => g != MuscleGroups.None && groups.HasFlag(g))
                    .Select(g => g == MuscleGroups.FullBody ? "Full body" : g.ToString()));

        /// <summary>Category order in the UI's selectors (not the enum's order).</summary>
        public static readonly ExerciseCategory[] Categories = { ExerciseCategory.Strength, ExerciseCategory.Cardio, ExerciseCategory.Mobility };
        public static readonly IList<string> CategoryLabels = new[] { "Strength", "Cardio", "Mobility" };

        public static ExerciseCategory CategoryAt(int index) => Categories[Math.Clamp(index, 0, Categories.Length - 1)];

        public static readonly (Equipment Value, string Label)[] EquipmentChoices =
        {
            (Equipment.Dumbbells, "Dumbbells"),
            (Equipment.Barbell, "Barbell & rack"),
            (Equipment.Machines, "Machines & cables"),
            (Equipment.Kettlebell, "Kettlebell"),
            (Equipment.PullUpBar, "Pull-up bar"),
            (Equipment.CardioMachines, "Bike / cardio machines"),
            (Equipment.Pool, "Pool"),
        };

        public static readonly (MobilityAreas Value, string Label)[] StretchChoices =
        {
            (MobilityAreas.Hips, "Hips"),
            (MobilityAreas.Hamstrings, "Hamstrings"),
            (MobilityAreas.Shoulders, "Shoulders"),
            (MobilityAreas.Spine, "Upper back"),
            (MobilityAreas.AnklesCalves, "Ankles & calves"),
        };

        public static readonly (Limitations Value, string Label)[] LimitationChoices =
        {
            (Limitations.Knees, "Knees"),
            (Limitations.LowerBack, "Lower back"),
            (Limitations.Shoulders, "Shoulders"),
            (Limitations.Wrists, "Wrists"),
            (Limitations.HighImpact, "No running or jumping"),
        };

        public static (string Title, string Unit) Describe(GoalTargets target) => target switch
        {
            GoalTargets.Calories => ("Calories", "kcal"),
            GoalTargets.Protein => ("Protein", "g"),
            GoalTargets.Carbs => ("Carbs", "g"),
            GoalTargets.Fat => ("Fat", "g"),
            GoalTargets.Steps => ("Steps", "steps"),
            GoalTargets.ActiveMinutesPerDay => ("Active time per day", "min"),
            _ => ("Active time per week", "min"),
        };
    }

    /// <summary>
    /// The plan builder. It starts with a short survey (what the user wants to achieve, and which parts of a plan
    /// should get them there), then asks only what those parts need:
    /// goals → approach → [body] → [activity] → [weight goal] → [training → equipment → schedule → progression → exercises] → review.
    /// All planning goes through <see cref="IHealthPlanService"/>; this only collects input and shows the result.
    /// </summary>
    public sealed class PlanSetupViewModel : ViewModelBase, IActivatable
    {
        private const int GoalsStep = 0, ApproachStep = 1, BodyStep = 2, ActivityStep = 3, GoalStep = 4, TrainingStep = 5,
            EquipmentStep = 6, ScheduleStep = 7, ProgressionStep = 8, ExercisesStep = 9, ReviewStep = 10, StepCount = 11;
        private static readonly int[] MinuteOptions = { 30, 45, 60, 90 };
        // The extra choice after the presets: the user's own value.
        private const int OwnPace = 3, OwnMinutes = 4;
        private static readonly Equipment HomeEquipment = Equipment.Dumbbells | Equipment.PullUpBar;
        // Which inputs each step is responsible for.
        private static readonly Dictionary<int, string[]> StepFields = new()
        {
            [GoalsStep] = new[] { PlanInputs.Goals },
            [BodyStep] = new[] { PlanInputs.Sex, PlanInputs.BirthDate, PlanInputs.HeightCm, PlanInputs.CurrentWeightKg, PlanInputs.BodyFatPercent },
            [ActivityStep] = new[] { PlanInputs.ActivityLevel, PlanInputs.MeasuredBmrKcal, PlanInputs.MaintenanceKcal },
            [GoalStep] = new[] { PlanInputs.TargetWeightKg, PlanInputs.TargetBodyFatPercent, PlanInputs.WeeklyChangeKg },
            [ScheduleStep] = new[] { PlanInputs.SessionsPerWeek, PlanInputs.MinutesPerSession },
        };

        private readonly IHealthPlanService _plan;
        private readonly IExerciseLibraryService _library;
        private readonly IGoalService _goals;
        private readonly ITrackingService _tracking;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;

        private bool _needsLoad = true;
        private HealthProfile? _existing;
        private decimal? _loggedWeight;
        private UserGoals _currentGoals = UserGoals.Untargeted;
        private PlanProposal? _proposal;
        private IReadOnlyList<ExerciseDefinition> _exercises = Array.Empty<ExerciseDefinition>();
        private readonly HashSet<Guid> _excluded = new();
        // What the user typed for each target on the review step (kept when going back and forth).
        private readonly Dictionary<GoalTargets, string> _targetText = new();
        private bool _isFirstRun;
        // Until the user picks an approach, it follows the goals.
        private bool _approachChosen;
        // Likewise for what to train for.
        private bool _trainingChosen;

        private int _step;
        private int _sexIndex = -1;
        private DateTime _birthDate;
        private string _height = string.Empty, _weight = string.Empty, _bodyFat = string.Empty;
        private string _knownBmr = string.Empty, _knownMaintenance = string.Empty, _ownPace = string.Empty, _ownMinutes = string.Empty;
        private string _targetWeight = string.Empty, _targetBodyFat = string.Empty;
        private int _rateIndex = (int)ChangeRate.Medium;
        private string _rateHint = string.Empty;
        private int _equipmentPreset;
        private int _sessions = 3;
        private int _minutesIndex = 1;
        private int _styleIndex = (int)SessionStyle.Mixed;
        private bool _includeWarmUp = true, _includeCoolDown = true;
        private int _exerciseFilter;
        private string _hiddenText = string.Empty;
        private string? _error;

        public PlanSetupViewModel(IHealthPlanService plan, IExerciseLibraryService library, IGoalService goals,
            ITrackingService tracking, INavigationService navigation, TimeProvider clock)
        {
            _clock = clock;
            _birthDate = DefaultBirthDate;
            _plan = plan;
            _library = library;
            _goals = goals;
            _tracking = tracking;
            _navigation = navigation;

            GoalChips = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Lose weight", (int)HealthGoals.LoseWeight, "Lose fat and get lighter"),
                new ChipItem("Gain weight", (int)HealthGoals.GainWeight, "Put on weight, ideally mostly muscle"),
                new ChipItem("Build muscle", (int)HealthGoals.BuildMuscle, "Get stronger and more defined"),
                new ChipItem("Improve fitness", (int)HealthGoals.ImproveFitness, "More stamina and energy"),
                new ChipItem("Stay healthy", (int)HealthGoals.StayHealthy, "Keep my weight and feel good"),
            });
            ApproachChips = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Calorie & macro targets", (int)PlanParts.CalorieTarget, "A daily calorie budget with protein, carbs and fat, worked out from your body and goal"),
                new ChipItem("Exercise plan", (int)PlanParts.ExercisePlan, "A weekly training plan that gets harder over time"),
                new ChipItem("Daily movement", (int)PlanParts.ActivityTargets, "Targets for steps and active time"),
                new ChipItem("Just track", (int)PlanParts.None, "Log food, weight and activity without any targets"),
            });
            Activities = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Sedentary", (int)ActivityLevel.Sedentary, "Desk job, little walking"),
                new ChipItem("Lightly active", (int)ActivityLevel.Light, "On your feet a bit, walks a few times a week"),
                new ChipItem("Moderately active", (int)ActivityLevel.Moderate, "Active most days, e.g. walking or cycling to work"),
                new ChipItem("Active", (int)ActivityLevel.Active, "On your feet all day or hard activity almost daily"),
                new ChipItem("Very active", (int)ActivityLevel.VeryActive, "Physical job plus regular sport"),
            });
            TrainingGoalChips = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Muscle & strength", (int)TrainingGoals.MuscleMass, "Get stronger and build muscle"),
                new ChipItem("Stamina", (int)TrainingGoals.Stamina, "Last longer: running, cycling, swimming"),
                new ChipItem("Fat loss", (int)TrainingGoals.BodyComposition, "Strength to keep muscle, cardio to burn more"),
                new ChipItem("Body shape", (int)TrainingGoals.Toning, "Tone and shape the areas you pick, in higher reps"),
                new ChipItem("Flexibility & mobility", (int)TrainingGoals.Flexibility, "Mobility sessions and stretches for tight areas"),
                new ChipItem("Posture & core", (int)TrainingGoals.Posture, "Upper back, shoulders and core, for standing and sitting tall"),
            });
            FlexibilityChips = new ObservableCollection<ChipItem>(PlanSetupText.StretchChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            ProgressionModeOptions = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Based on my feedback", (int)ProgressionMode.Feedback, "Rate sessions as you go; regular check-ins set the next step"),
                new ChipItem("Fixed schedule", (int)ProgressionMode.Schedule, "The same step every week, whatever happens"),
            });
            CheckInOptions = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Every week", 1),
                new ChipItem("Every 2 weeks", 2),
            });
            FocusChips = new ObservableCollection<ChipItem>(
                new[] { MuscleGroups.Legs, MuscleGroups.Glutes, MuscleGroups.Back, MuscleGroups.Chest, MuscleGroups.Shoulders, MuscleGroups.Arms, MuscleGroups.Core }
                    .Select(g => new ChipItem(g.ToString(), (int)g)));
            ExperienceOptions = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Beginner", (int)ExperienceLevel.Beginner, "New to training or back after a long break: fewer sets, full-body sessions"),
                new ChipItem("Intermediate", (int)ExperienceLevel.Intermediate, "Training regularly for a while"),
                new ChipItem("Advanced", (int)ExperienceLevel.Advanced, "Years of steady training: more sets and exercises"),
            });
            EquipmentChips = new ObservableCollection<ChipItem>(PlanSetupText.EquipmentChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            LimitationChips = new ObservableCollection<ChipItem>(PlanSetupText.LimitationChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            ProgressionOptions = new ObservableCollection<ChipItem>(new[]
            {
                new ChipItem("Off", (int)ProgressionRate.Off, "Same sessions every week"),
                new ChipItem("Gentle", (int)ProgressionRate.Gentle, "A rep every two weeks, 5 % more cardio time a week"),
                new ChipItem("Steady", (int)ProgressionRate.Steady, "A rep a week, 10 % more cardio time a week"),
                new ChipItem("Ambitious", (int)ProgressionRate.Ambitious, "Two reps a week, 15 % more cardio time a week"),
            });
            var first = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            Days = new ObservableCollection<DayToggle>(Enumerable.Range(0, 7).Select(i => new DayToggle((DayOfWeek)((first + i) % 7), i)));

            BackCommand = new AsyncRelayCommand(BackAsync);
            NextCommand = new AsyncRelayCommand(NextAsync);
            ApplyCommand = new AsyncRelayCommand(ApplyAsync);
            SelectOptionCommand = new RelayCommand(x => SelectOption((ChipItem)x!));
            ToggleChipCommand = new RelayCommand(x => ToggleChip((ChipItem)x!));
            ToggleDayCommand = new RelayCommand(x => ((DayToggle)x!).IsSelected = !((DayToggle)x!).IsSelected);
            CycleExerciseCommand = new AsyncRelayCommand(x => CycleExerciseAsync((ExerciseChoiceItem)x!));
            AddExerciseCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<ExerciseEditorViewModel>(vm => vm.StartNew(PlanSetupText.CategoryAt(ExerciseFilter))));
            SuggestTargetWeightCommand = new RelayCommand(SuggestTargetWeight);
            SkipCommand = new AsyncRelayCommand(SkipAsync);
            IncreaseSessionsCommand = new RelayCommand(() => SessionsPerWeek = Math.Min(7, SessionsPerWeek + 1));
            DecreaseSessionsCommand = new RelayCommand(() => SessionsPerWeek = Math.Max(0, SessionsPerWeek - 1));
        }

        // Steps
        public int Step
        {
            get => _step;
            private set
            {
                if (!SetProperty(ref _step, value)) return;
                Error = null;
                OnPropertiesChanged(nameof(IsGoalsStep), nameof(IsApproachStep), nameof(IsBodyStep), nameof(IsActivityStep), nameof(IsGoalStep),
                    nameof(IsTrainingStep), nameof(IsEquipmentStep), nameof(IsScheduleStep), nameof(IsProgressionStep), nameof(IsExercisesStep),
                    nameof(IsReviewStep), nameof(IsNotReviewStep), nameof(StepTitle));
                OnPlanShapeChanged();
            }
        }

        public bool IsGoalsStep => Step == GoalsStep;
        public bool IsApproachStep => Step == ApproachStep;
        public bool IsBodyStep => Step == BodyStep;
        public bool IsActivityStep => Step == ActivityStep;
        public bool IsGoalStep => Step == GoalStep;
        public bool IsTrainingStep => Step == TrainingStep;
        public bool IsEquipmentStep => Step == EquipmentStep;
        public bool IsScheduleStep => Step == ScheduleStep;
        public bool IsProgressionStep => Step == ProgressionStep;
        public bool IsExercisesStep => Step == ExercisesStep;
        public bool IsReviewStep => Step == ReviewStep;
        public bool IsNotReviewStep => Step != ReviewStep;

        /// <summary>Counts only the steps the chosen approach needs.</summary>
        public string StepCaption
        {
            get
            {
                var shown = Enumerable.Range(0, StepCount).Where(IsShown).ToList();
                return $"Step {shown.Count(x => x <= Step)} of {shown.Count}";
            }
        }

        public string StepTitle => Step switch
        {
            GoalsStep => "Your goals",
            ApproachStep => "Your approach",
            BodyStep => "About you",
            ActivityStep => "Everyday activity",
            GoalStep => "Your weight goal",
            TrainingStep => "Training",
            EquipmentStep => "Equipment & limitations",
            ScheduleStep => "Schedule & sessions",
            ProgressionStep => "Getting harder",
            ExercisesStep => "Exercises",
            _ => "Your plan",
        };
        public string NextText => NextShown(Step) != ReviewStep ? "Next" : Parts == PlanParts.None ? "Continue" : "Build my plan";

        /// <summary>Opened by itself on the first start: it can be skipped, and the app goes on tracking without targets.</summary>
        public bool IsFirstRun { get => _isFirstRun; private set => SetProperty(ref _isFirstRun, value); }

        // Survey
        public ObservableCollection<ChipItem> GoalChips { get; }
        public ObservableCollection<ChipItem> ApproachChips { get; }
        public HealthGoals HealthGoals => (HealthGoals)Flags(GoalChips);
        public PlanParts Parts => (PlanParts)Flags(ApproachChips);
        private bool Wants(PlanParts part) => (Parts & part) != 0;
        private bool ChangesWeight => (HealthGoals & (HealthGoals.LoseWeight | HealthGoals.GainWeight)) != 0;
        public string ApproachHint
        {
            get
            {
                var suggested = HealthProfile.SuggestedParts(HealthGoals);
                var names = ApproachChips.Where(x => x.Value != 0 && (suggested & (PlanParts)x.Value) != 0).Select(x => x.Label.ToLowerInvariant()).ToList();
                return names.Count == 0 ? "Pick one or more, or just track."
                    : $"Suggested for your goals: {string.Join(" and ", names)}. Anything you leave out is tracked without a target.";
            }
        }

        // Body
        public IList<string> SexOptions { get; } = new[] { "Female", "Male" };
        public int SexIndex { get => _sexIndex; set => SetProperty(ref _sexIndex, value); }
        public DateTime BirthDate { get => _birthDate; set => SetProperty(ref _birthDate, value.Date); }
        public DateTime LatestBirthDate => _clock.Today().AddYears(-13);
        private DateTime DefaultBirthDate => _clock.Today().AddYears(-30);
        public string Height { get => _height; set => SetProperty(ref _height, value); }
        public string Weight { get => _weight; set { if (SetProperty(ref _weight, value)) UpdateRateHint(); } }
        public string BodyFat { get => _bodyFat; set { if (SetProperty(ref _bodyFat, value)) OnPropertyChanged(nameof(CanSuggestTargetWeight)); } }
        /// <summary>Sex, age, height and body fat feed the calorie formulas; without a calorie target only the weight is asked.</summary>
        public bool NeedsBodyDetails => Wants(PlanParts.CalorieTarget);
        public string BodyCaption => NeedsBodyDetails
            ? "The calorie formulas need a few facts about your body."
            : "Your weight lets the plan estimate the calories your sessions burn.";

        // Activity and known energy figures
        public ObservableCollection<ChipItem> Activities { get; }
        public string KnownBmr { get => _knownBmr; set { if (SetProperty(ref _knownBmr, value)) UpdateRateHint(); } }
        public string KnownMaintenance
        {
            get => _knownMaintenance;
            set
            {
                if (!SetProperty(ref _knownMaintenance, value)) return;
                OnPropertyChanged(nameof(ActivityCaption));
                UpdateRateHint();
            }
        }
        /// <summary>Known energy figures only matter for a calorie target.</summary>
        public bool ShowsKnownNumbers => Wants(PlanParts.CalorieTarget);
        public string ActivityCaption => string.IsNullOrWhiteSpace(KnownMaintenance) || !ShowsKnownNumbers
            ? "How active are you on a normal day, not counting planned workouts?"
            : "Optional: your maintenance calories already include your everyday activity. It still sets the step target.";

        // Weight goal
        public string TargetWeight { get => _targetWeight; set { if (SetProperty(ref _targetWeight, value)) UpdateRateHint(); } }
        public string TargetBodyFat
        {
            get => _targetBodyFat;
            set
            {
                if (!SetProperty(ref _targetBodyFat, value)) return;
                OnPropertyChanged(nameof(CanSuggestTargetWeight));
                UpdateRateHint();
            }
        }
        public bool CanSuggestTargetWeight => Parse.PositiveDecimal(BodyFat) != null && Parse.PositiveDecimal(TargetBodyFat) != null;
        public IList<string> RateOptions { get; } = new[] { "Slow", "Medium", "Fast", "Own" };
        public int RateIndex
        {
            get => _rateIndex;
            set
            {
                if (!SetProperty(ref _rateIndex, value)) return;
                OnPropertyChanged(nameof(IsOwnPace));
                UpdateRateHint();
            }
        }
        public bool IsOwnPace => RateIndex == OwnPace;
        /// <summary>The user's own pace in kg per week.</summary>
        public string OwnPaceText { get => _ownPace; set { if (SetProperty(ref _ownPace, value)) UpdateRateHint(); } }
        public string RateHint { get => _rateHint; private set { if (SetProperty(ref _rateHint, value)) OnPropertyChanged(nameof(HasRateHint)); } }
        public bool HasRateHint => RateHint.Length > 0;

        // Training (what to train for starts from the survey's goals)
        public ObservableCollection<ChipItem> TrainingGoalChips { get; }
        public ObservableCollection<ChipItem> FlexibilityChips { get; }
        private bool Trains(TrainingGoals goal) => TrainingGoalChips.Any(x => x.IsSelected && x.Value == (int)goal);
        public bool ShowsFlexibilityAreas => Trains(TrainingGoals.Flexibility);
        public string FocusTitle => Trains(TrainingGoals.Toning) ? "Areas to shape" : "Focus on (optional)";
        public string FocusHint => Trains(TrainingGoals.Toning)
            ? "Up to two exercises for each on every strength day, 12–15 reps."
            : "Focus areas get extra exercises in every strength session.";
        public ObservableCollection<ChipItem> FocusChips { get; }
        public ObservableCollection<ChipItem> ExperienceOptions { get; }

        // Equipment & limitations
        public IList<string> EquipmentPresets { get; } = new[] { "Full gym", "Home", "Bodyweight", "Custom" };
        public int EquipmentPreset
        {
            get => _equipmentPreset;
            set
            {
                if (!SetProperty(ref _equipmentPreset, value)) return;
                var equipment = value switch { 0 => Equipment.FullGym, 1 => HomeEquipment, 2 => Equipment.None, _ => (Equipment?)null };
                if (equipment is { } e)
                    foreach (var chip in EquipmentChips) chip.IsSelected = e.HasFlag((Equipment)chip.Value);
            }
        }
        public ObservableCollection<ChipItem> EquipmentChips { get; }
        public ObservableCollection<ChipItem> LimitationChips { get; }

        // Schedule & session structure
        public ObservableCollection<DayToggle> Days { get; }
        public int SessionsPerWeek { get => _sessions; set { if (SetProperty(ref _sessions, value)) OnPropertyChanged(nameof(SessionsText)); } }
        public string SessionsText => SessionsPerWeek == 1 ? "1 session a week" : $"{SessionsPerWeek} sessions a week";
        public IList<string> MinuteLabels { get; } = MinuteOptions.Select(x => $"{x} min").Append("Other").ToList();
        public int MinutesIndex { get => _minutesIndex; set { if (SetProperty(ref _minutesIndex, value)) OnPropertyChanged(nameof(IsOwnMinutes)); } }
        public bool IsOwnMinutes => MinutesIndex == OwnMinutes;
        public string OwnMinutesText { get => _ownMinutes; set => SetProperty(ref _ownMinutes, value); }
        public IList<string> StyleOptions { get; } = new[] { "Steady", "Mixed", "Intense" };
        public int StyleIndex { get => _styleIndex; set { if (SetProperty(ref _styleIndex, value)) OnPropertyChanged(nameof(StyleHint)); } }
        public string StyleHint => (SessionStyle)Math.Max(0, StyleIndex) switch
        {
            SessionStyle.Steady => "Longer, even-paced cardio and normal rests between sets.",
            SessionStyle.Intense => "Interval cardio and short rests: harder, but more done in less time.",
            _ => "Cardio alternates between steady sessions and intervals.",
        };
        public bool IncludeWarmUp { get => _includeWarmUp; set => SetProperty(ref _includeWarmUp, value); }
        public bool IncludeCoolDown { get => _includeCoolDown; set => SetProperty(ref _includeCoolDown, value); }

        /// <summary>A notification on the day a check-in is due, at <see cref="ReminderTime"/>.</summary>
        public bool CheckInReminder { get => _checkInReminder; set => SetProperty(ref _checkInReminder, value); }
        public TimeSpan ReminderTime { get => _reminderTime; set => SetProperty(ref _reminderTime, value); }
        private bool _checkInReminder = true;
        private TimeSpan _reminderTime = HealthProfile.DefaultReminderTime;

        // Progression
        public ObservableCollection<ChipItem> ProgressionModeOptions { get; }
        public ObservableCollection<ChipItem> CheckInOptions { get; }
        private ProgressionMode SelectedMode => (ProgressionMode)(Selected(ProgressionModeOptions) ?? (int)ProgressionMode.Feedback);
        private ProgressionRate SelectedRate => (ProgressionRate)(Selected(ProgressionOptions) ?? (int)ProgressionRate.Steady);
        /// <summary>Check-ins only matter when the plan progresses by feedback.</summary>
        public bool ShowsCheckIns => SelectedMode == ProgressionMode.Feedback && SelectedRate != ProgressionRate.Off;
        public string ProgressionStepTitle => SelectedMode == ProgressionMode.Feedback ? "Step size" : "How quickly";
        public ObservableCollection<ChipItem> ProgressionOptions { get; }
        public string ProgressionDescription { get; private set; } = string.Empty;
        public string ProgressionExample { get; private set; } = string.Empty;
        public bool HasProgressionExample => ProgressionExample.Length > 0;

        // Exercises
        public IList<string> ExerciseFilters => PlanSetupText.CategoryLabels;
        public int ExerciseFilter { get => _exerciseFilter; set { if (SetProperty(ref _exerciseFilter, value)) FilterExercises(); } }
        public ObservableCollection<ExerciseChoiceItem> Exercises { get; } = new();
        public string HiddenText { get => _hiddenText; private set { if (SetProperty(ref _hiddenText, value)) OnPropertyChanged(nameof(HasHiddenText)); } }
        public bool HasHiddenText => HiddenText.Length > 0;

        // Review
        public string KcalText { get; private set; } = string.Empty;
        public string MacroText { get; private set; } = string.Empty;
        public string EnergyText { get; private set; } = string.Empty;
        public bool HasEnergyText => EnergyText.Length > 0;
        public string RateText { get; private set; } = string.Empty;
        public bool HasRateText => RateText.Length > 0;
        /// <summary>A calorie target will apply (the plan's or the user's own); otherwise calories are just counted.</summary>
        public bool HasCalorieTarget { get; private set; }
        public bool TracksCaloriesOnly => !HasCalorieTarget;
        public ObservableCollection<ReviewTarget> Targets { get; } = new();
        public ObservableCollection<NoteItem> Notes { get; } = new();
        public bool HasNotes => Notes.Count > 0;
        public ObservableCollection<ProposedSessionItem> Sessions { get; } = new();
        public bool HasSessions => Sessions.Count > 0;

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand BackCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand ApplyCommand { get; }
        public ICommand SelectOptionCommand { get; }
        public ICommand ToggleChipCommand { get; }
        public ICommand ToggleDayCommand { get; }
        public ICommand CycleExerciseCommand { get; }
        public ICommand AddExerciseCommand { get; }
        public ICommand SuggestTargetWeightCommand { get; }
        public ICommand SkipCommand { get; }
        public ICommand IncreaseSessionsCommand { get; }
        public ICommand DecreaseSessionsCommand { get; }

        /// <summary>Call when the page is pushed; the saved profile is loaded when it appears.</summary>
        public void Start()
        {
            _needsLoad = true;
            IsFirstRun = false;
            Step = GoalsStep;
        }

        /// <summary>Call when the app opens the builder by itself on the first start.</summary>
        public void StartFirstRun()
        {
            Start();
            IsFirstRun = true;
        }

        public async Task ActivateAsync()
        {
            if (_needsLoad)
            {
                _needsLoad = false;
                await LoadAsync();
            }
            // Coming back from adding an exercise: show it.
            _exercises = (await _library.GetAllAsync())
                .Where(x => x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown)
                .ToList();
            FilterExercises();
        }

        private async Task LoadAsync()
        {
            _existing = await _plan.GetProfileAsync();
            _loggedWeight = await _plan.GetCurrentWeightAsync();
            _currentGoals = await _goals.GetGoalsAsync();
            _proposal = null;
            // Targets set by hand earlier start out filled in; clearing one hands it back to the plan.
            _targetText.Clear();
            foreach (var target in UserGoals.Each.Where(t => _currentGoals.IsLocked(t) && _currentGoals.HasTarget(t)))
                _targetText[target] = Format.Input(_currentGoals.Get(target));

            var p = _existing ?? new HealthProfile();
            var hadPlan = p.PlanStartedOn != null;
            // A plan from before the survey: start from the answers it implies.
            var goals = p.Goals != HealthGoals.None || !hadPlan ? p.Goals : ImpliedGoals(p, _loggedWeight);
            foreach (var chip in GoalChips) chip.IsSelected = goals.HasFlag((HealthGoals)chip.Value);
            _approachChosen = hadPlan || p.Goals != HealthGoals.None;
            foreach (var chip in ApproachChips)
                chip.IsSelected = _approachChosen && (chip.Value == 0 ? p.Parts == PlanParts.None : p.Parts.HasFlag((PlanParts)chip.Value));

            SexIndex = p.Sex is { } sex ? (int)sex : -1;
            BirthDate = p.BirthDate ?? DefaultBirthDate;
            Height = Format.Input(p.HeightCm);
            Weight = Format.Input(_loggedWeight);
            BodyFat = Format.Input(p.BodyFatPercent);
            Select(Activities, p.ActivityLevel is { } a ? (int)a : null);
            KnownBmr = Format.Input(p.MeasuredBmrKcal);
            KnownMaintenance = Format.Input(p.MaintenanceKcal);
            TargetWeight = Format.Input(p.TargetWeightKg);
            TargetBodyFat = Format.Input(p.TargetBodyFatPercent);
            OwnPaceText = Format.Input(p.WeeklyChangeKg);
            RateIndex = p.WeeklyChangeKg != null ? OwnPace : (int)p.Rate;

            _trainingChosen = hadPlan;
            foreach (var chip in TrainingGoalChips) chip.IsSelected = _trainingChosen && p.TrainingGoals.HasFlag((TrainingGoals)chip.Value);
            foreach (var chip in FlexibilityChips) chip.IsSelected = p.FlexibilityAreas.HasFlag((MobilityAreas)chip.Value);
            foreach (var chip in FocusChips) chip.IsSelected = p.FocusAreas.HasFlag((MuscleGroups)chip.Value);
            Select(ExperienceOptions, (int)p.Experience);

            foreach (var chip in EquipmentChips) chip.IsSelected = p.Equipment.HasFlag((Equipment)chip.Value);
            SyncEquipmentPreset();
            foreach (var chip in LimitationChips) chip.IsSelected = p.Limitations.HasFlag((Limitations)chip.Value);

            foreach (var day in Days) day.IsSelected = p.PreferredDays.Contains(day.Day);
            SessionsPerWeek = p.SessionsPerWeek;
            var preset = Array.IndexOf(MinuteOptions, p.MinutesPerSession);
            MinutesIndex = preset >= 0 ? preset : OwnMinutes;
            OwnMinutesText = preset >= 0 ? string.Empty : Format.Input(p.MinutesPerSession);
            StyleIndex = (int)p.Style;
            IncludeWarmUp = p.IncludeWarmUp;
            IncludeCoolDown = p.IncludeCoolDown;

            Select(ProgressionOptions, (int)p.Progression);
            Select(ProgressionModeOptions, (int)p.ProgressionMode);
            Select(CheckInOptions, Math.Clamp(p.CheckInWeeks, 1, 2));
            CheckInReminder = p.CheckInReminder;
            ReminderTime = p.CheckInReminderTime;
            UpdateProgression();
            OnTrainingChanged();

            _excluded.Clear();
            _excluded.UnionWith(p.ExcludedExerciseIds);
            UpdateRateHint();
            OnPlanShapeChanged();
        }

        /// <summary>The survey answers a plan made before the survey existed stands for.</summary>
        private static HealthGoals ImpliedGoals(HealthProfile p, decimal? weight)
        {
            var goals = HealthGoals.None;
            if (weight is { } w && p.EffectiveTargetWeightKg(w) is { } t && Math.Abs(t - w) >= 0.5m)
                goals |= t < w ? HealthGoals.LoseWeight : HealthGoals.GainWeight;
            if (p.TrainingGoals.HasFlag(TrainingGoals.MuscleMass)) goals |= HealthGoals.BuildMuscle;
            if (p.TrainingGoals.HasFlag(TrainingGoals.Stamina)) goals |= HealthGoals.ImproveFitness;
            return goals == HealthGoals.None ? HealthGoals.StayHealthy : goals;
        }

        /// <summary>Whether the chosen approach needs a step.</summary>
        private bool IsShown(int step) => step switch
        {
            GoalsStep or ApproachStep or ReviewStep => true,
            BodyStep => Wants(PlanParts.CalorieTarget) || Wants(PlanParts.ExercisePlan),
            ActivityStep => Wants(PlanParts.CalorieTarget) || Wants(PlanParts.ActivityTargets),
            GoalStep => Wants(PlanParts.CalorieTarget) && ChangesWeight,
            _ => Wants(PlanParts.ExercisePlan),
        };

        private int NextShown(int step)
        {
            var next = step + 1;
            while (next < ReviewStep && !IsShown(next)) next++;
            return Math.Min(next, ReviewStep);
        }

        private int? PreviousShown(int step)
        {
            var previous = step - 1;
            while (previous >= 0 && !IsShown(previous)) previous--;
            return previous >= 0 ? previous : null;
        }

        /// <summary>The survey answers decide which steps and fields are shown.</summary>
        private void OnPlanShapeChanged() => OnPropertiesChanged(nameof(HealthGoals), nameof(Parts), nameof(StepCaption), nameof(NextText),
            nameof(ApproachHint), nameof(NeedsBodyDetails), nameof(BodyCaption), nameof(ShowsKnownNumbers), nameof(ActivityCaption));

        private static void Select(IEnumerable<ChipItem> options, int? value)
        {
            foreach (var item in options) item.IsSelected = item.Value == value;
        }

        private static int? Selected(IEnumerable<ChipItem> options) => options.FirstOrDefault(x => x.IsSelected)?.Value;

        private static int Flags(IEnumerable<ChipItem> chips) => chips.Where(x => x.IsSelected).Aggregate(0, (f, x) => f | x.Value);

        private HealthProfile BuildProfile()
        {
            // Start from the saved profile so plan bookkeeping (start date, learned adjustment) carries over.
            var p = _existing?.Clone() ?? new HealthProfile();
            p.Goals = HealthGoals;
            p.Parts = Parts;
            var training = (TrainingGoals)Flags(TrainingGoalChips);
            p.TrainingGoals = training != TrainingGoals.None ? training : HealthProfile.TrainingFor(HealthGoals);
            p.FlexibilityAreas = (MobilityAreas)Flags(FlexibilityChips);
            p.Sex = SexIndex >= 0 ? (Sex)SexIndex : null;
            p.BirthDate = BirthDate;
            p.HeightCm = Parse.PositiveDecimal(Height);
            p.BodyFatPercent = Parse.PositiveDecimal(BodyFat);
            p.ActivityLevel = Selected(Activities) is { } a ? (ActivityLevel)a : null;
            p.MeasuredBmrKcal = Parse.PositiveDecimal(KnownBmr);
            p.MaintenanceKcal = Parse.PositiveDecimal(KnownMaintenance);
            if (ChangesWeight)
            {
                p.TargetWeightKg = Parse.PositiveDecimal(TargetWeight);
                p.TargetBodyFatPercent = Parse.PositiveDecimal(TargetBodyFat);
                if (IsOwnPace)
                    p.WeeklyChangeKg = Parse.PositiveDecimal(OwnPaceText);
                else
                {
                    p.Rate = (ChangeRate)Math.Clamp(RateIndex, 0, OwnPace - 1);
                    p.WeeklyChangeKg = null;
                }
            }
            else
            {
                // Keeping the weight: no weight goal (what was typed stays on screen in case the goals change back).
                p.TargetWeightKg = p.TargetBodyFatPercent = p.WeeklyChangeKg = null;
            }
            p.FocusAreas = (MuscleGroups)Flags(FocusChips);
            p.Experience = (ExperienceLevel)(Selected(ExperienceOptions) ?? (int)ExperienceLevel.Intermediate);
            p.Equipment = (Equipment)Flags(EquipmentChips);
            p.Limitations = (Limitations)Flags(LimitationChips);
            p.SessionsPerWeek = SessionsPerWeek;
            p.MinutesPerSession = IsOwnMinutes
                ? Parse.PositiveInt(OwnMinutesText) ?? p.MinutesPerSession
                : MinuteOptions[Math.Clamp(MinutesIndex, 0, MinuteOptions.Length - 1)];
            p.PreferredDays = Days.Where(x => x.IsSelected).Select(x => x.Day).ToList();
            p.Style = (SessionStyle)Math.Max(0, StyleIndex);
            p.IncludeWarmUp = IncludeWarmUp;
            p.IncludeCoolDown = IncludeCoolDown;
            p.Progression = SelectedRate;
            p.ProgressionMode = SelectedMode;
            p.CheckInWeeks = Selected(CheckInOptions) ?? 2;
            p.CheckInReminder = CheckInReminder;
            p.CheckInReminderTime = ReminderTime;
            p.ExcludedExerciseIds = _excluded.ToList();
            return p;
        }

        private void SelectOption(ChipItem item)
        {
            foreach (var list in new[] { Activities, ExperienceOptions, ProgressionOptions, ProgressionModeOptions, CheckInOptions })
            {
                if (!list.Contains(item)) continue;
                foreach (var other in list) other.IsSelected = other == item;
            }
            if (ProgressionOptions.Contains(item) || ExperienceOptions.Contains(item) || ProgressionModeOptions.Contains(item)) UpdateProgression();
        }

        private void ToggleChip(ChipItem chip)
        {
            chip.IsSelected = !chip.IsSelected;
            if (EquipmentChips.Contains(chip)) SyncEquipmentPreset();
            if (TrainingGoalChips.Contains(chip))
            {
                _trainingChosen = true;
                OnTrainingChanged();
            }

            if (GoalChips.Contains(chip))
            {
                // Losing and gaining weight exclude each other.
                var other = (HealthGoals)chip.Value switch
                {
                    HealthGoals.LoseWeight => HealthGoals.GainWeight,
                    HealthGoals.GainWeight => HealthGoals.LoseWeight,
                    _ => HealthGoals.None,
                };
                if (chip.IsSelected && other != HealthGoals.None)
                    GoalChips.Single(x => x.Value == (int)other).IsSelected = false;
                OnPlanShapeChanged();
            }
            else if (ApproachChips.Contains(chip))
            {
                _approachChosen = true;
                // "Just track" and the plan parts exclude each other.
                if (chip.IsSelected)
                    foreach (var other in ApproachChips.Where(x => x != chip && (x.Value == 0) != (chip.Value == 0)))
                        other.IsSelected = false;
                OnPlanShapeChanged();
            }
        }

        /// <summary>Until the user picks an approach themselves, it follows what the goals suggest.</summary>
        /// <summary>Until the user picks what to train for, it follows the survey's goals.</summary>
        private void SuggestTraining()
        {
            if (_trainingChosen) return;
            var suggested = HealthProfile.TrainingFor(HealthGoals);
            foreach (var chip in TrainingGoalChips) chip.IsSelected = suggested.HasFlag((TrainingGoals)chip.Value);
            OnTrainingChanged();
        }

        private void OnTrainingChanged() => OnPropertiesChanged(nameof(ShowsFlexibilityAreas), nameof(FocusTitle), nameof(FocusHint));

        private void SuggestApproach()
        {
            if (_approachChosen) return;
            var suggested = HealthProfile.SuggestedParts(HealthGoals);
            foreach (var chip in ApproachChips)
                chip.IsSelected = chip.Value == 0 ? suggested == PlanParts.None : suggested.HasFlag((PlanParts)chip.Value);
            OnPlanShapeChanged();
        }

        /// <summary>Show the preset that matches the ticked equipment, or Custom.</summary>
        private void SyncEquipmentPreset()
        {
            var equipment = (Equipment)Flags(EquipmentChips);
            _equipmentPreset = equipment == Equipment.FullGym || equipment == (Equipment.FullGym | Equipment.Pool) ? 0
                : equipment == HomeEquipment ? 1
                : equipment == Equipment.None ? 2
                : 3;
            OnPropertyChanged(nameof(EquipmentPreset));
        }

        private void UpdateRateHint()
        {
            if (Parse.PositiveDecimal(Weight) is not { } weight) { RateHint = string.Empty; return; }
            var profile = BuildProfile();
            if (PlanInputs.Check(profile, weight, _clock.Today(), PlanParts.CalorieTarget).Count > 0) { RateHint = string.Empty; return; }

            var estimate = EnergyCalculator.Estimate(profile, weight, _clock.Today());
            RateHint = DescribeRate(estimate.Direction, estimate.WeeklyChangeKg, estimate.TargetKcal, estimate.EstimatedTargetDate);
        }

        /// <summary>The chosen rate in words, plus a worked example of a strength and a cardio session over eight weeks.</summary>
        private void UpdateProgression()
        {
            var rate = (ProgressionRate)(Selected(ProgressionOptions) ?? (int)ProgressionRate.Steady);
            var byFeedback = SelectedMode == ProgressionMode.Feedback && rate != ProgressionRate.Off;
            ProgressionDescription = byFeedback
                ? "Rate each session when you mark it done: too easy, just right, hard or couldn't finish. At each check-in, "
                  + "too easy moves a session two steps up, just right one step, hard keeps it, and couldn't finish steps it back. "
                  + "Sessions that were too hard can be swapped for a shorter version or a gentler exercise.\n"
                  + "A step is one week's worth of: " + ExercisePlanGenerator.DescribeProgression(rate)
                : ExercisePlanGenerator.DescribeProgression(rate);
            ProgressionExample = string.Empty;

            if (ExercisePlanGenerator.Settings(rate) is { } settings)
            {
                var experience = (ExperienceLevel)(Selected(ExperienceOptions) ?? (int)ExperienceLevel.Intermediate);
                var (sets, maxSets) = experience switch
                {
                    ExperienceLevel.Beginner => (2, 3),
                    ExperienceLevel.Advanced => (4, 5),
                    _ => (3, 4),
                };
                var start = _clock.Today();
                var squat = new PlannedExercise(Guid.Empty, "Squat", new[] { start.DayOfWeek })
                {
                    Sets = sets, Reps = 10,
                    Progression = new Progression(start, settings.RepsPerWeek, 0, 10 + ExercisePlanGenerator.RepRange, maxSets, null),
                };
                var run = new PlannedExercise(Guid.Empty, "Cardio", new[] { start.DayOfWeek })
                {
                    DurationMinutes = 20,
                    Progression = new Progression(start, 0, settings.DurationPercentPerWeek, null, null, 40),
                };
                string Strength(int week) { var x = squat.AsOf(start.AddDays(7 * (week - 1))); return $"{x.Sets} × {x.Reps}"; }
                string Cardio(int week) => $"{run.AsOf(start.AddDays(7 * (week - 1))).DurationMinutes} min";
                ProgressionExample = (byFeedback ? "If every session feels just right:\n" : string.Empty) +
                    $"Strength: week 1 {Strength(1)} → week 4 {Strength(4)} → week 8 {Strength(8)} → week 12 {Strength(12)}\n" +
                    $"Cardio: week 1 {Cardio(1)} → week 4 {Cardio(4)} → week 8 {Cardio(8)} (up to a limit)";
            }
            OnPropertiesChanged(nameof(ProgressionDescription), nameof(ProgressionExample), nameof(HasProgressionExample),
                nameof(ShowsCheckIns), nameof(ProgressionStepTitle));
        }

        private static string DescribeRate(GoalDirection direction, decimal weeklyChangeKg, decimal targetKcal, DateTime? targetDate)
        {
            var kcal = $"{Format.Number(targetKcal)} kcal a day";
            var eta = targetDate is { } date ? $" · there around {date.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}" : string.Empty;
            return direction switch
            {
                GoalDirection.Recomposition => $"Same weight, less body fat · {kcal}",
                _ when weeklyChangeKg < 0 => $"About {Format.Smart(Math.Abs(weeklyChangeKg))} kg less per week · {kcal}{eta}",
                _ when weeklyChangeKg > 0 => $"About {Format.Smart(weeklyChangeKg)} kg more per week · {kcal}{eta}",
                _ => $"Keep your weight · {kcal}",
            };
        }

        private void SuggestTargetWeight()
        {
            if (Parse.PositiveDecimal(Weight) is not { } weight) { Error = "Enter your current weight first."; return; }
            if (BuildProfile().WeightForTargetBodyFat(weight) is { } target)
                TargetWeight = Format.Input(target);
        }

        /// <summary>Only exercises that suit the chosen equipment and limitations are offered.</summary>
        private void FilterExercises()
        {
            var category = PlanSetupText.CategoryAt(ExerciseFilter);
            var equipment = (Equipment)Flags(EquipmentChips);
            var limitations = (Limitations)Flags(LimitationChips);
            var ofCategory = _exercises.Where(x => x.Category == category).ToList();
            var suitable = ofCategory.Where(x => x.SuitsUser(equipment, limitations)).ToList();
            Exercises.Replace(suitable.Select(x => new ExerciseChoiceItem(x, _excluded.Contains(x.Id))));
            var hidden = ofCategory.Count - suitable.Count;
            HiddenText = hidden == 0 ? string.Empty
                : $"{hidden} more {(hidden == 1 ? "isn't" : "aren't")} shown: {(hidden == 1 ? "it needs" : "they need")} other equipment or {(hidden == 1 ? "is" : "are")} hard on an area you're sparing.";
        }

        /// <summary>Tap cycles: neutral → favourite → excluded → neutral.</summary>
        private async Task CycleExerciseAsync(ExerciseChoiceItem item)
        {
            if (item.IsFavourite)
            {
                item.IsFavourite = false;
                item.IsExcluded = true;
                _excluded.Add(item.Exercise.Id);
            }
            else if (item.IsExcluded)
            {
                item.IsExcluded = false;
                _excluded.Remove(item.Exercise.Id);
            }
            else
            {
                item.IsFavourite = true;
            }
            item.Changed();
            item.Exercise.IsFavourite = item.IsFavourite;
            await _library.SetFavouriteAsync(item.Exercise.Id, item.IsFavourite);
        }

        private async Task BackAsync()
        {
            if (PreviousShown(Step) is { } previous) Step = previous;
            else if (IsFirstRun) await SkipAsync();
            else await _navigation.PopAsync();
        }

        /// <summary>
        /// Leaves the first-start builder without a plan. What was entered is kept as a draft profile, which also
        /// stops the builder from opening by itself again; the plan can be set up later from Home or Profile.
        /// </summary>
        private async Task SkipAsync()
        {
            var draft = BuildProfile();
            // The date picker always shows a date; don't keep the default as if the user had entered it.
            if (_existing?.BirthDate == null && BirthDate == DefaultBirthDate) draft.BirthDate = null;
            await _plan.SaveProfileAsync(draft);
            await _navigation.PopAsync();
        }

        private async Task NextAsync()
        {
            if (!CheckNumbers() || !CheckChoices()) return;
            if (Step == GoalsStep)
            {
                SuggestApproach();
                SuggestTraining();
            }

            var profile = BuildProfile();
            var weight = Parse.PositiveDecimal(Weight);
            var missing = await _plan.GetMissingInputsAsync(profile, weight);
            // Only this step's (and earlier steps') fields block going on.
            var relevant = StepFields.Where(x => x.Key <= Step).SelectMany(x => x.Value).ToHashSet();
            if (missing.FirstOrDefault(x => relevant.Contains(x.Field)) is { } problem)
            {
                Error = problem.Question;
                return;
            }

            if (Step == EquipmentStep) FilterExercises();
            var next = NextShown(Step);
            if (next == ReviewStep)
            {
                try
                {
                    _proposal = await _plan.PreviewAsync(profile, weight);
                }
                catch (InvalidOperationException ex)
                {
                    Error = ex.Message;
                    return;
                }
                ShowProposal(_proposal);
            }
            Step = next;
        }

        /// <summary>Text that is there but isn't a number is an error, not a missing value.</summary>
        private bool CheckNumbers()
        {
            static bool Bad(string text) => !string.IsNullOrWhiteSpace(text) && Parse.PositiveDecimal(text) == null;

            var bad = Step switch
            {
                BodyStep when NeedsBodyDetails && Bad(Height) => "Height should be a number in cm.",
                BodyStep when Bad(Weight) => "Weight should be a number in kg.",
                BodyStep when NeedsBodyDetails && Bad(BodyFat) => "Body fat should be a number in %.",
                ActivityStep when ShowsKnownNumbers && Bad(KnownBmr) => "BMR should be a number in kcal.",
                ActivityStep when ShowsKnownNumbers && Bad(KnownMaintenance) => "Maintenance calories should be a number in kcal.",
                GoalStep when Bad(TargetWeight) => "Target weight should be a number in kg.",
                GoalStep when Bad(TargetBodyFat) => "Target body fat should be a number in %.",
                GoalStep when IsOwnPace && string.IsNullOrWhiteSpace(OwnPaceText) => "Enter your pace in kg per week, or pick one of the others.",
                GoalStep when IsOwnPace && Bad(OwnPaceText) => "Pace should be a number in kg per week.",
                ScheduleStep when IsOwnMinutes && Parse.PositiveInt(OwnMinutesText) == null => "Session length should be a whole number of minutes.",
                _ => null,
            };
            Error = bad;
            return bad == null;
        }

        private bool CheckChoices()
        {
            Error = Step switch
            {
                GoalsStep when HealthGoals == HealthGoals.None => "Pick at least one goal.",
                ApproachStep when !ApproachChips.Any(x => x.IsSelected) => "Pick at least one way to get there, or Just track.",
                TrainingStep when !TrainingGoalChips.Any(x => x.IsSelected) => "Pick at least one thing to train for.",
                TrainingStep when Selected(ExperienceOptions) == null => "How experienced are you with training?",
                _ => null,
            };
            return Error == null;
        }

        private void ShowProposal(PlanProposal proposal)
        {
            EnergyText = proposal.Energy is { } energy
                ? $"BMR {Format.Number(energy.Bmr)} · daily use {Format.Number(energy.Tdee)} kcal"
                    + (proposal.Bmi is { } bmi ? $" · BMI {Format.OneDecimal(bmi)}" + (proposal.TargetBmi is { } t ? $" → {Format.OneDecimal(t)}" : string.Empty) : string.Empty)
                : string.Empty;

            var proposed = proposal.ToGoals();
            Targets.Replace(UserGoals.Each.Select((t, i) =>
            {
                var (title, unit) = PlanSetupText.Describe(t);
                return new ReviewTarget(t, title, unit, proposed.TargetOrNull(t), _targetText.GetValueOrDefault(t, string.Empty),
                    i < UserGoals.Each.Count - 1, OnTargetChanged);
            }));
            Notes.Replace(proposal.Notes.Select(x => new NoteItem(x.Message, x.Kind == PlanNoteKind.Warning)));
            Sessions.Replace(proposal.Sessions.Select((x, i) =>
            {
                var planned = x.ToPlannedExercise(_clock.Today());
                return new ProposedSessionItem(x.Name, $"{PlanText.Days(planned)} · {PlanText.Detail(planned)}", x.Reason,
                    PlanText.Progression(planned), i < proposal.Sessions.Count - 1);
            }));
            UpdateMacroProposals();
            OnPropertiesChanged(nameof(EnergyText), nameof(HasEnergyText), nameof(HasSessions), nameof(HasNotes));
        }

        private ReviewTarget TargetRow(GoalTargets target) => Targets.Single(x => x.Target == target);

        private void OnTargetChanged(ReviewTarget row)
        {
            _targetText[row.Target] = row.Text;
            if (row.Target == GoalTargets.Calories) UpdateMacroProposals();
            else UpdateSummary();
        }

        /// <summary>The plan's macros follow the calorie target, including one the user typed in.</summary>
        private void UpdateMacroProposals()
        {
            if (_proposal == null) return;
            var planKcal = _proposal.Energy?.TargetKcal;
            var macros = TargetRow(GoalTargets.Calories).Value is { } kcal && kcal != planKcal
                ? _proposal.MacrosFor(kcal) ?? _proposal.Macros
                : _proposal.Macros;
            TargetRow(GoalTargets.Protein).Proposed = macros?.ProteinGrams;
            TargetRow(GoalTargets.Carbs).Proposed = macros?.CarbsGrams;
            TargetRow(GoalTargets.Fat).Proposed = macros?.FatGrams;
            UpdateSummary();
        }

        /// <summary>The headline numbers, with the user's own targets in place of the plan's.</summary>
        private void UpdateSummary()
        {
            if (_proposal == null) return;
            var calories = TargetRow(GoalTargets.Calories);
            HasCalorieTarget = calories.Value != null;
            KcalText = calories.Value is { } kcal ? Format.Number(kcal) : string.Empty;
            string Macro(GoalTargets t) => TargetRow(t).Value is { } g ? $"{Format.Number(g)} g" : "no target";
            MacroText = $"Protein {Macro(GoalTargets.Protein)} · Carbs {Macro(GoalTargets.Carbs)} · Fat {Macro(GoalTargets.Fat)}";

            RateText = string.Empty;
            if (_proposal.Energy is { } energy && calories.Value is { } target)
            {
                if (!calories.IsManual)
                {
                    RateText = DescribeRate(energy.Direction, energy.WeeklyChangeKg, energy.TargetKcal, energy.EstimatedTargetDate);
                }
                else
                {
                    var weekly = _proposal.WeeklyChangeAt(target)!.Value;
                    DateTime? eta = null;
                    if (_proposal.TargetWeightKg is { } goal && _proposal.WeightKg is { } now && weekly != 0
                        && Math.Sign(weekly) == Math.Sign(goal - now) && Math.Abs(goal - now) >= 0.5m)
                        eta = _clock.Today().AddDays((double)Math.Ceiling(Math.Abs(goal - now) / Math.Abs(weekly) * 7m));
                    // With their own calories, the outcome follows the numbers rather than the goal.
                    var direction = energy.Direction == GoalDirection.Recomposition && weekly < 0 ? GoalDirection.Lose : energy.Direction;
                    RateText = DescribeRate(direction, weekly, target, eta);
                }
            }
            OnPropertiesChanged(nameof(KcalText), nameof(MacroText), nameof(RateText), nameof(HasRateText),
                nameof(HasCalorieTarget), nameof(TracksCaloriesOnly));
        }

        private async Task ApplyAsync()
        {
            if (_proposal == null) return;
            if (Targets.FirstOrDefault(x => x.IsInvalid) is { } bad)
            {
                Error = $"{bad.Title} should be a number in {bad.Unit}, or empty to use the plan's value.";
                return;
            }
            Error = null;

            // A newly entered weight becomes a weigh-in, so the plan follows it from now on.
            if (_proposal.WeightKg is { } weight && weight != _loggedWeight)
                await _tracking.AddWeightEntry(weight);

            await _plan.ApplyAsync(_proposal, new PlanApplyOptions
            {
                Overrides = Targets.Where(x => x.IsManual).ToDictionary(x => x.Target, x => x.Manual!.Value),
                // Targets left empty go (back) to the plan, which sets them or leaves them without a target.
                Unlock = Targets.Where(x => !x.IsManual).Aggregate(GoalTargets.None, (all, x) => all | x.Target),
                Source = ChangeSource.Wizard,
            });
            await _navigation.PopAsync();
        }
    }
}
