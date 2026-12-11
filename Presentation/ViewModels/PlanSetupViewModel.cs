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

    /// <summary>A target on the review step: the plan's value, or the user's own.</summary>
    public sealed class ReviewTarget : ViewModelBase
    {
        private decimal? _manual;

        public ReviewTarget(GoalTargets target, string title, string unit, decimal proposed, decimal? manual, bool showDivider)
        {
            Target = target;
            Title = title;
            Unit = unit;
            Proposed = proposed;
            _manual = manual;
            ShowDivider = showDivider;
        }

        public GoalTargets Target { get; }
        public string Title { get; }
        public string Unit { get; }
        public decimal Proposed { get; }
        public bool ShowDivider { get; }

        public decimal? Manual
        {
            get => _manual;
            set
            {
                if (SetProperty(ref _manual, value))
                    OnPropertiesChanged(nameof(IsManual), nameof(ValueText), nameof(ProposedText));
            }
        }

        public bool IsManual => Manual != null;
        public string ValueText => $"{Format.Number(Manual ?? Proposed)} {Unit}";
        public string ProposedText => IsManual ? $"Plan suggests {Format.Number(Proposed)} {Unit}" : string.Empty;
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
    /// The plan setup wizard: body → activity → goal → training goals → equipment → schedule → progression →
    /// exercises → review. All planning goes through <see cref="IHealthPlanService"/>; this only collects input
    /// and shows the result.
    /// </summary>
    public sealed class PlanSetupViewModel : ViewModelBase, IActivatable
    {
        private const int BodyStep = 0, ActivityStep = 1, GoalStep = 2, TrainingGoalsStep = 3, EquipmentStep = 4,
            ScheduleStep = 5, ProgressionStep = 6, ExercisesStep = 7, ReviewStep = 8, StepCount = 9;
        private static readonly int[] MinuteOptions = { 30, 45, 60, 90 };
        private static readonly Equipment HomeEquipment = Equipment.Dumbbells | Equipment.PullUpBar;
        // Which inputs each step is responsible for (steps without required inputs are empty).
        private static readonly string[][] StepFields =
        {
            new[] { PlanInputs.Sex, PlanInputs.BirthDate, PlanInputs.HeightCm, PlanInputs.CurrentWeightKg, PlanInputs.BodyFatPercent },
            new[] { PlanInputs.ActivityLevel },
            new[] { PlanInputs.TargetWeightKg, PlanInputs.TargetBodyFatPercent },
            Array.Empty<string>(),
            Array.Empty<string>(),
            new[] { PlanInputs.SessionsPerWeek, PlanInputs.MinutesPerSession },
            Array.Empty<string>(),
            Array.Empty<string>(),
        };

        private readonly IHealthPlanService _plan;
        private readonly IExerciseLibraryService _library;
        private readonly IGoalService _goals;
        private readonly ITrackingService _tracking;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;

        private bool _needsLoad = true;
        private HealthProfile? _existing;
        private decimal? _loggedWeight;
        private UserGoals _currentGoals = UserGoals.Default;
        private PlanProposal? _proposal;
        private IReadOnlyList<ExerciseDefinition> _exercises = Array.Empty<ExerciseDefinition>();
        private readonly HashSet<Guid> _excluded = new();
        private readonly Dictionary<GoalTargets, decimal> _overrides = new();
        private GoalTargets _unlock;

        private int _step;
        private int _sexIndex = -1;
        private DateTime _birthDate;
        private string _height = string.Empty, _weight = string.Empty, _bodyFat = string.Empty;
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
            ITrackingService tracking, IDialogService dialogs, INavigationService navigation, TimeProvider clock)
        {
            _clock = clock;
            _birthDate = DefaultBirthDate;
            _plan = plan;
            _library = library;
            _goals = goals;
            _tracking = tracking;
            _dialogs = dialogs;
            _navigation = navigation;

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
                new ChipItem("Stamina", (int)TrainingGoals.Stamina),
                new ChipItem("Muscle mass", (int)TrainingGoals.MuscleMass),
                new ChipItem("Body composition", (int)TrainingGoals.BodyComposition),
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
            EditTargetCommand = new AsyncRelayCommand(x => EditTargetAsync((ReviewTarget)x!));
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
                OnPropertiesChanged(nameof(IsBodyStep), nameof(IsActivityStep), nameof(IsGoalStep), nameof(IsTrainingGoalsStep),
                    nameof(IsEquipmentStep), nameof(IsScheduleStep), nameof(IsProgressionStep), nameof(IsExercisesStep),
                    nameof(IsReviewStep), nameof(IsNotReviewStep), nameof(StepTitle), nameof(StepCaption), nameof(NextText));
            }
        }

        public bool IsBodyStep => Step == BodyStep;
        public bool IsActivityStep => Step == ActivityStep;
        public bool IsGoalStep => Step == GoalStep;
        public bool IsTrainingGoalsStep => Step == TrainingGoalsStep;
        public bool IsEquipmentStep => Step == EquipmentStep;
        public bool IsScheduleStep => Step == ScheduleStep;
        public bool IsProgressionStep => Step == ProgressionStep;
        public bool IsExercisesStep => Step == ExercisesStep;
        public bool IsReviewStep => Step == ReviewStep;
        public bool IsNotReviewStep => Step != ReviewStep;
        public string StepCaption => $"Step {Step + 1} of {StepCount}";
        public string StepTitle => Step switch
        {
            BodyStep => "About you",
            ActivityStep => "Everyday activity",
            GoalStep => "Your goal",
            TrainingGoalsStep => "What to train for",
            EquipmentStep => "Equipment & limitations",
            ScheduleStep => "Schedule & sessions",
            ProgressionStep => "Getting harder",
            ExercisesStep => "Exercises",
            _ => "Your plan",
        };
        public string NextText => Step == ExercisesStep ? "Build my plan" : "Next";

        // Body
        public IList<string> SexOptions { get; } = new[] { "Female", "Male" };
        public int SexIndex { get => _sexIndex; set => SetProperty(ref _sexIndex, value); }
        public DateTime BirthDate { get => _birthDate; set => SetProperty(ref _birthDate, value.Date); }
        public DateTime LatestBirthDate => _clock.Today().AddYears(-13);
        private DateTime DefaultBirthDate => _clock.Today().AddYears(-30);
        public string Height { get => _height; set => SetProperty(ref _height, value); }
        public string Weight { get => _weight; set { if (SetProperty(ref _weight, value)) UpdateRateHint(); } }
        public string BodyFat { get => _bodyFat; set { if (SetProperty(ref _bodyFat, value)) OnPropertyChanged(nameof(CanSuggestTargetWeight)); } }

        // Activity
        public ObservableCollection<ChipItem> Activities { get; }

        // Goal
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
        public IList<string> RateOptions { get; } = new[] { "Slow", "Medium", "Fast" };
        public int RateIndex { get => _rateIndex; set { if (SetProperty(ref _rateIndex, value)) UpdateRateHint(); } }
        public string RateHint { get => _rateHint; private set { if (SetProperty(ref _rateHint, value)) OnPropertyChanged(nameof(HasRateHint)); } }
        public bool HasRateHint => RateHint.Length > 0;

        // Training goals
        public ObservableCollection<ChipItem> TrainingGoalChips { get; }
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
        public IList<string> MinuteLabels { get; } = MinuteOptions.Select(x => $"{x} min").ToList();
        public int MinutesIndex { get => _minutesIndex; set => SetProperty(ref _minutesIndex, value); }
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

        // Progression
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
        public string RateText { get; private set; } = string.Empty;
        public ObservableCollection<ReviewTarget> Targets { get; } = new();
        public ObservableCollection<NoteItem> Notes { get; } = new();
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
        public ICommand EditTargetCommand { get; }
        public ICommand IncreaseSessionsCommand { get; }
        public ICommand DecreaseSessionsCommand { get; }

        /// <summary>Call when the page is pushed; the saved profile is loaded when it appears.</summary>
        public void Start()
        {
            _needsLoad = true;
            Step = BodyStep;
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
            _overrides.Clear();
            _unlock = GoalTargets.None;
            _proposal = null;

            var p = _existing ?? new HealthProfile();
            SexIndex = p.Sex is { } sex ? (int)sex : -1;
            BirthDate = p.BirthDate ?? DefaultBirthDate;
            Height = Format.Input(p.HeightCm);
            Weight = Format.Input(_loggedWeight);
            BodyFat = Format.Input(p.BodyFatPercent);
            Select(Activities, p.ActivityLevel is { } a ? (int)a : null);
            TargetWeight = Format.Input(p.TargetWeightKg);
            TargetBodyFat = Format.Input(p.TargetBodyFatPercent);
            RateIndex = (int)p.Rate;

            foreach (var chip in TrainingGoalChips) chip.IsSelected = p.TrainingGoals.HasFlag((TrainingGoals)chip.Value);
            foreach (var chip in FocusChips) chip.IsSelected = p.FocusAreas.HasFlag((MuscleGroups)chip.Value);
            Select(ExperienceOptions, (int)p.Experience);

            foreach (var chip in EquipmentChips) chip.IsSelected = p.Equipment.HasFlag((Equipment)chip.Value);
            SyncEquipmentPreset();
            foreach (var chip in LimitationChips) chip.IsSelected = p.Limitations.HasFlag((Limitations)chip.Value);

            foreach (var day in Days) day.IsSelected = p.PreferredDays.Contains(day.Day);
            SessionsPerWeek = p.SessionsPerWeek;
            MinutesIndex = Math.Max(0, Array.FindIndex(MinuteOptions, m => m >= p.MinutesPerSession));
            StyleIndex = (int)p.Style;
            IncludeWarmUp = p.IncludeWarmUp;
            IncludeCoolDown = p.IncludeCoolDown;

            Select(ProgressionOptions, (int)p.Progression);
            UpdateProgression();

            _excluded.Clear();
            _excluded.UnionWith(p.ExcludedExerciseIds);
            UpdateRateHint();
        }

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
            p.Sex = SexIndex >= 0 ? (Sex)SexIndex : null;
            p.BirthDate = BirthDate;
            p.HeightCm = Parse.PositiveDecimal(Height);
            p.BodyFatPercent = Parse.PositiveDecimal(BodyFat);
            p.ActivityLevel = Selected(Activities) is { } a ? (ActivityLevel)a : null;
            p.TargetWeightKg = Parse.PositiveDecimal(TargetWeight);
            p.TargetBodyFatPercent = Parse.PositiveDecimal(TargetBodyFat);
            p.Rate = (ChangeRate)Math.Max(0, RateIndex);
            p.TrainingGoals = (TrainingGoals)Flags(TrainingGoalChips);
            p.FocusAreas = (MuscleGroups)Flags(FocusChips);
            p.Experience = (ExperienceLevel)(Selected(ExperienceOptions) ?? (int)ExperienceLevel.Intermediate);
            p.Equipment = (Equipment)Flags(EquipmentChips);
            p.Limitations = (Limitations)Flags(LimitationChips);
            p.SessionsPerWeek = SessionsPerWeek;
            p.MinutesPerSession = MinuteOptions[Math.Clamp(MinutesIndex, 0, MinuteOptions.Length - 1)];
            p.PreferredDays = Days.Where(x => x.IsSelected).Select(x => x.Day).ToList();
            p.Style = (SessionStyle)Math.Max(0, StyleIndex);
            p.IncludeWarmUp = IncludeWarmUp;
            p.IncludeCoolDown = IncludeCoolDown;
            p.Progression = (ProgressionRate)(Selected(ProgressionOptions) ?? (int)ProgressionRate.Steady);
            p.ExcludedExerciseIds = _excluded.ToList();
            return p;
        }

        private void SelectOption(ChipItem item)
        {
            foreach (var list in new[] { Activities, ExperienceOptions, ProgressionOptions })
            {
                if (!list.Contains(item)) continue;
                foreach (var other in list) other.IsSelected = other == item;
            }
            if (ProgressionOptions.Contains(item) || ExperienceOptions.Contains(item)) UpdateProgression();
        }

        private void ToggleChip(ChipItem chip)
        {
            chip.IsSelected = !chip.IsSelected;
            if (EquipmentChips.Contains(chip)) SyncEquipmentPreset();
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
            if (PlanInputs.Check(profile, weight, _clock.Today()).Count > 0) { RateHint = string.Empty; return; }

            var estimate = EnergyCalculator.Estimate(profile, weight, _clock.Today());
            RateHint = DescribeRate(estimate);
        }

        /// <summary>The chosen rate in words, plus a worked example of a strength and a cardio session over eight weeks.</summary>
        private void UpdateProgression()
        {
            var rate = (ProgressionRate)(Selected(ProgressionOptions) ?? (int)ProgressionRate.Steady);
            ProgressionDescription = ExercisePlanGenerator.DescribeProgression(rate);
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
                ProgressionExample =
                    $"Strength: week 1 {Strength(1)} → week 4 {Strength(4)} → week 8 {Strength(8)} → week 12 {Strength(12)}\n" +
                    $"Cardio: week 1 {Cardio(1)} → week 4 {Cardio(4)} → week 8 {Cardio(8)} (up to a limit)";
            }
            OnPropertiesChanged(nameof(ProgressionDescription), nameof(ProgressionExample), nameof(HasProgressionExample));
        }

        private static string DescribeRate(EnergyEstimate estimate)
        {
            var kcal = $"{Format.Number(estimate.TargetKcal)} kcal a day";
            var eta = estimate.EstimatedTargetDate is { } date ? $" · there around {date.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}" : string.Empty;
            return estimate.Direction switch
            {
                GoalDirection.Lose => $"About {Format.Smart(Math.Abs(estimate.WeeklyChangeKg))} kg less per week · {kcal}{eta}",
                GoalDirection.Gain => $"About {Format.Smart(estimate.WeeklyChangeKg)} kg more per week · {kcal}{eta}",
                GoalDirection.Recomposition => $"Same weight, less body fat · {kcal}",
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
            if (Step == BodyStep) await _navigation.PopAsync();
            else Step--;
        }

        private async Task NextAsync()
        {
            if (!CheckNumbers() || !CheckChoices()) return;

            var profile = BuildProfile();
            var weight = Parse.PositiveDecimal(Weight);
            var missing = await _plan.GetMissingInputsAsync(profile, weight);
            // Only this step's (and earlier steps') fields block going on.
            var relevant = StepFields.Take(Step + 1).SelectMany(x => x).ToHashSet();
            if (missing.FirstOrDefault(x => relevant.Contains(x.Field)) is { } problem)
            {
                Error = problem.Question;
                return;
            }

            if (Step == EquipmentStep) FilterExercises();
            if (Step == ExercisesStep)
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
            Step++;
        }

        /// <summary>Text that is there but isn't a number is an error, not a missing value.</summary>
        private bool CheckNumbers()
        {
            static bool Bad(string text) => !string.IsNullOrWhiteSpace(text) && Parse.PositiveDecimal(text) == null;

            var bad = Step switch
            {
                BodyStep when Bad(Height) => "Height should be a number in cm.",
                BodyStep when Bad(Weight) => "Weight should be a number in kg.",
                BodyStep when Bad(BodyFat) => "Body fat should be a number in %.",
                GoalStep when Bad(TargetWeight) => "Target weight should be a number in kg.",
                GoalStep when Bad(TargetBodyFat) => "Target body fat should be a number in %.",
                _ => null,
            };
            Error = bad;
            return bad == null;
        }

        private bool CheckChoices()
        {
            Error = Step switch
            {
                TrainingGoalsStep when !TrainingGoalChips.Any(x => x.IsSelected) => "Pick at least one thing to train for.",
                TrainingGoalsStep when Selected(ExperienceOptions) == null => "How experienced are you with training?",
                _ => null,
            };
            return Error == null;
        }

        private void ShowProposal(PlanProposal proposal)
        {
            KcalText = Format.Number(proposal.Energy.TargetKcal);
            MacroText = $"Protein {Format.Number(proposal.Macros.ProteinGrams)} g · Carbs {Format.Number(proposal.Macros.CarbsGrams)} g · Fat {Format.Number(proposal.Macros.FatGrams)} g";
            EnergyText = $"BMR {Format.Number(proposal.Energy.Bmr)} · daily use {Format.Number(proposal.Energy.Tdee)} kcal"
                + (proposal.Bmi is { } bmi ? $" · BMI {Format.OneDecimal(bmi)}" + (proposal.TargetBmi is { } t ? $" → {Format.OneDecimal(t)}" : string.Empty) : string.Empty);
            RateText = DescribeRate(proposal.Energy);

            var proposed = proposal.ToGoals();
            Targets.Replace(UserGoals.Each.Select((t, i) =>
            {
                var (title, unit) = PlanSetupText.Describe(t);
                decimal? manual = _overrides.TryGetValue(t, out var v) ? v
                    : _currentGoals.IsLocked(t) && !_unlock.HasFlag(t) ? _currentGoals.Get(t)
                    : null;
                return new ReviewTarget(t, title, unit, proposed.Get(t), manual, i < UserGoals.Each.Count - 1);
            }));
            Notes.Replace(proposal.Notes.Select(x => new NoteItem(x.Message, x.Kind == PlanNoteKind.Warning)));
            Sessions.Replace(proposal.Sessions.Select((x, i) =>
            {
                var planned = x.ToPlannedExercise(_clock.Today());
                return new ProposedSessionItem(x.Name, $"{PlanText.Days(planned)} · {PlanText.Detail(planned)}", x.Reason,
                    PlanText.Progression(planned), i < proposal.Sessions.Count - 1);
            }));
            OnPropertiesChanged(nameof(KcalText), nameof(MacroText), nameof(EnergyText), nameof(RateText), nameof(HasSessions));
        }

        private async Task EditTargetAsync(ReviewTarget row)
        {
            const string SetByHand = "Set my own value", UsePlan = "Use the plan's value";
            var choice = row.IsManual
                ? await _dialogs.ChooseAsync(row.Title, SetByHand, UsePlan)
                : SetByHand;
            if (choice == UsePlan)
            {
                _overrides.Remove(row.Target);
                _unlock |= row.Target;
                row.Manual = null;
                return;
            }
            if (choice != SetByHand) return;

            var value = await _dialogs.PromptNumberAsync(row.Title, $"Your own target in {row.Unit}. The plan won't change it.", row.Manual ?? row.Proposed, "Set");
            if (value == null) return;
            var rounded = Math.Round(value.Value);
            _overrides[row.Target] = rounded;
            _unlock &= ~row.Target;
            row.Manual = rounded;
        }

        private async Task ApplyAsync()
        {
            if (_proposal == null) return;

            // A newly entered weight becomes a weigh-in, so the plan follows it from now on.
            if (_proposal.WeightKg != _loggedWeight)
                await _tracking.AddWeightEntry(_proposal.WeightKg);

            await _plan.ApplyAsync(_proposal, new PlanApplyOptions
            {
                Overrides = new Dictionary<GoalTargets, decimal>(_overrides),
                Unlock = _unlock,
                Source = ChangeSource.Wizard,
            });
            await _navigation.PopAsync();
        }
    }
}
