using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.Persistence.Consumables;
using ApplicationLibrary.Persistence.Supplements;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using ApplicationServices.EventRouting.Types;
using Domain.Tracking;
using Domain.Types;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed class HomeViewModel : ViewModelBase, IActivatable
    {
        private const int HighlightedMicronutrients = 3;

        private readonly IDailySummaryService _dailySummaryService;
        private readonly ITrackingService _trackingService;
        private readonly IExercisePlanService _plan;
        private readonly IConsumableRepository _consumables;
        private readonly ISupplementQueries _supplements;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;
        private readonly MainViewModel _main;
        private readonly IHealthPlanService _healthPlan;
        private readonly ITrainingCheckInService _checkIns;
        private readonly IUiDispatcher _dispatcher;
        private readonly TimeProvider _clock;
        private bool _hasHealthPlan = true;
        private CheckIn? _checkIn;
        private readonly Dictionary<Guid, string> _names = new();

        private DateTime _selectedDate;
        private DailySummary? _summary;
        private WeekActivity? _week;
        private bool _hasLoaded;

        public HomeViewModel(
            IDailySummaryService dailySummaryService,
            ITrackingService trackingService,
            IExercisePlanService plan,
            IConsumableRepository consumables,
            ISupplementQueries supplements,
            IDialogService dialogs,
            INavigationService navigation,
            IEventBus eventBus,
            MainViewModel main,
            IHealthPlanService healthPlan,
            ITrainingCheckInService checkIns,
            IUiDispatcher dispatcher,
            TimeProvider clock)
        {
            _checkIns = checkIns;
            CheckInCommand = new AsyncRelayCommand(() => _navigation.PushAsync<CheckInViewModel>());
            _clock = clock;
            _selectedDate = clock.Today();
            _dispatcher = dispatcher;
            _healthPlan = healthPlan;
            SetUpPlanCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<PlanSetupViewModel>(vm => vm.Start()));
            _dailySummaryService = dailySummaryService;
            _trackingService = trackingService;
            _plan = plan;
            _consumables = consumables;
            _supplements = supplements;
            _dialogs = dialogs;
            _navigation = navigation;
            _main = main;

            PreviousDayCommand = new AsyncRelayCommand(() => ChangeDayAsync(-1));
            NextDayCommand = new AsyncRelayCommand(() => ChangeDayAsync(1), () => SelectedDate < _clock.Today());
            AddCommand = new RelayCommand(_main.OpenAddSheet);
            SetStepsCommand = new AsyncRelayCommand(SetStepsAsync);
            LogSessionCommand = new AsyncRelayCommand(x => LogSessionAsync((PlannedSessionItem)x!));
            ShowMicronutrientsCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<MicronutrientsViewModel>(vm => vm.Show(SelectedDate)));
            DeleteEntryCommand = new AsyncRelayCommand(x => DeleteEntryAsync((EntryItem)x!));

            // This view model lives as long as the app, so subscribing once is safe (no leak per navigation).
            Refresh<IntakeLogged>(eventBus);
            Refresh<ExcersizeLogged>(eventBus);
            Refresh<WeightLogged>(eventBus);
            Refresh<StepsLogged>(eventBus);
            Refresh<SupplementLogged>(eventBus);
            Refresh<EntryDeleted>(eventBus);
            // The plan updates the targets after weigh-ins (and the wizard after setup).
            Refresh<GoalsChanged>(eventBus);
        }

        public DateTime SelectedDate
        {
            get => _selectedDate;
            private set
            {
                if (!SetProperty(ref _selectedDate, value)) return;
                OnPropertyChanged(nameof(DayTitle));
                OnPropertyChanged(nameof(DateText));
                ((AsyncRelayCommand)NextDayCommand).RaiseCanExecuteChanged();
            }
        }

        public string DayTitle => Format.RelativeDay(SelectedDate, _clock.Today());
        public string DateText => Format.LongDate(SelectedDate);

        // Calorie budget: the goal plus what was burned. Days before any goals were set have no target (N/A);
        // calories tracked without a target just show what was eaten.
        private DailyGoal? Target => _summary?.Target;
        private bool HasTarget => Target != null;
        private bool HasCalorieTarget => Target?.CalorieTarget != null;
        private bool TracksWithoutTarget => HasTarget && !HasCalorieTarget;
        private decimal EatenKcal => _summary?.Consumed.Calories ?? 0;
        private decimal GoalKcal => Target?.CalorieTarget ?? 0;
        private decimal BurnedKcal => _summary?.CaloriesBurned ?? 0;
        public double Eaten => HasCalorieTarget ? (double)EatenKcal : 0;
        public double Budget => Math.Max((double)(GoalKcal + BurnedKcal), 1);
        public double Remaining => Budget - (double)EatenKcal;
        public bool IsOverBudget => HasCalorieTarget && Remaining < 0;
        public string RemainingText => HasCalorieTarget ? Format.Number(Math.Abs(Remaining))
            : TracksWithoutTarget ? EatenText
            : Format.NotAvailable;
        public string RemainingCaption => TracksWithoutTarget ? "kcal eaten · no target"
            : !HasTarget ? "no calorie target on this day"
            : IsOverBudget ? "kcal over budget" : "kcal remaining";
        public string BudgetText => HasCalorieTarget ? $"Budget {Format.Number(Budget)} kcal"
            : TracksWithoutTarget ? "No calorie target"
            : $"Budget {Format.NotAvailable}";
        public string EatenText => Format.Number(EatenKcal);
        public string GoalText => HasCalorieTarget ? Format.Number(GoalKcal) : TracksWithoutTarget ? "None" : Format.NotAvailable;
        public string BurnedText => (BurnedKcal > 0 ? "+" : "") + Format.Number(BurnedKcal);

        // Macros
        public MeterItem Protein => Macro(_summary?.Consumed.Protein ?? 0, Target?.ProteinGrams);
        public MeterItem Carbs => Macro(_summary?.Consumed.Carbs ?? 0, Target?.CarbsGrams);
        public MeterItem Fat => Macro(_summary?.Consumed.Fat ?? 0, Target?.FatGrams);
        private MeterItem Macro(decimal value, decimal? target) =>
            HasTarget ? MeterItem.Of(value, target, "g") : MeterItem.WithoutTarget(value, "g");
        public string MacroNote => _summary is { IntakeCount: > 0, HasMacroData: false }
            ? "Quick kcal entries don't count towards macros."
            : string.Empty;
        public bool HasMacroNote => !string.IsNullOrEmpty(MacroNote);

        // Steps
        public string StepsText => _summary?.Steps is { } steps ? Format.Number((decimal)steps) : Format.Missing;
        public string StepsGoalText => _summary?.Steps == null
            ? "Tap to enter steps"
            : Target?.Steps is { } stepsGoal ? $"of {Format.Number((decimal)stepsGoal)} goal"
            : HasTarget ? "no goal" : $"goal {Format.NotAvailable}";
        public double StepsProgress => Ratio(_summary?.Steps, Target?.Steps);

        // Active minutes
        public string ActiveText => Format.Number((decimal)(_summary?.ActiveMinutes ?? 0));
        public string ActiveGoalText => _week == null
            ? string.Empty
            : $"of {(Target?.ActiveMinutes is { } minutes ? minutes.ToString() : Format.NotAvailable)} min · "
              + $"{_week.Minutes}/{(_week.Goal is { } weekGoal ? weekGoal.ToString() : Format.NotAvailable)} this week";
        public double ActiveProgress => Ratio(_summary?.ActiveMinutes, Target?.ActiveMinutes);

        // Planned exercise
        public ObservableCollection<PlannedSessionItem> Sessions { get; } = new();
        public bool HasSessions => Sessions.Count > 0;
        public string PlanSummary => HasSessions ? $"{Sessions.Count(x => x.IsDone)} of {Sessions.Count} done" : string.Empty;
        public string PlanEmptyText => "Nothing planned. Set up your weekly plan under Profile.";

        // Micronutrients
        public ObservableCollection<MicronutrientItem> Micronutrients { get; } = new();
        public bool HasMicronutrients => Micronutrients.Count > 0;
        public string AllMicronutrientsText => $"All {Domain.Types.Micronutrients.All.Count}";

        // Log
        public ObservableCollection<EntryItem> Entries { get; } = new();
        public bool HasEntries => Entries.Count > 0;
        public string LogSummary => HasEntries
            ? $"{_summary?.IntakeCount ?? 0} logged · {EatenText} kcal"
            : "Nothing logged yet";

        public ICommand PreviousDayCommand { get; }
        public ICommand NextDayCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand SetStepsCommand { get; }
        public ICommand LogSessionCommand { get; }
        public ICommand ShowMicronutrientsCommand { get; }
        public ICommand DeleteEntryCommand { get; }
        public ICommand SetUpPlanCommand { get; }
        public ICommand CheckInCommand { get; }

        /// <summary>A training check-in is due (the plan progresses by feedback).</summary>
        public bool ShowCheckIn => _checkIn != null;
        public string CheckInText => _checkIn is { } c
            ? $"How did training go since {Format.ShortDate(c.From)}? Your answers set the next sessions."
            : string.Empty;

        /// <summary>Offer the plan setup until the user has a plan.</summary>
        public bool ShowPlanSetup => !_hasHealthPlan;

        public Task ActivateAsync()
        {
            // Coming back after midnight should show the new day, not yesterday.
            if (_hasLoaded && SelectedDate > _clock.Today())
                SelectedDate = _clock.Today();
            return LoadAsync();
        }

        private void Refresh<TEvent>(IEventBus bus) where TEvent : IEvent =>
            bus.Subscribe<TEvent>(_ =>
            {
                if (_hasLoaded)
                    _dispatcher.Post(async () => await LoadAsync());
                return Task.CompletedTask;
            });

        private Task ChangeDayAsync(int days)
        {
            var target = SelectedDate.AddDays(days);
            if (target > _clock.Today()) return Task.CompletedTask;
            SelectedDate = target;
            return LoadAsync();
        }

        private async Task LoadAsync()
        {
            var date = SelectedDate;
            _hasHealthPlan = await _healthPlan.HasPlanAsync();
            _checkIn = _hasHealthPlan ? await _checkIns.GetCheckInAsync() : null;
            OnPropertiesChanged(nameof(ShowPlanSetup), nameof(ShowCheckIn), nameof(CheckInText));
            var summary = await _dailySummaryService.GetDailySummaryAsync(date);
            var week = await _dailySummaryService.GetWeekActivityAsync(date);
            var sessions = await _plan.GetSessionsAsync(date);
            var entries = (await _trackingService.GetTimeSeriesEntries(date)).Where(x => x is not StepsEntry).ToList();

            var items = new List<EntryItem>();
            for (var i = 0; i < entries.Count; i++)
                items.Add(await ToItemAsync(entries[i], showDivider: i < entries.Count - 1));

            // A newer day switch may have happened while loading.
            if (date != SelectedDate) return;

            _summary = summary;
            _week = week;
            Entries.Replace(items);
            Sessions.Replace(sessions.Select((x, i) =>
                new PlannedSessionItem(x.Exercise, x.Exercise.Name, PlanText.Detail(x.Exercise), x.IsDone, i < sessions.Count - 1)));
            Micronutrients.Replace(summary.Micronutrients
                .Where(x => x.HasData)
                .OrderByDescending(x => x.IsOverLimit)
                .ThenBy(x => x.Info.IsUpperLimit ? 1 : 0)
                .ThenBy(x => x.Progress)
                .Take(HighlightedMicronutrients)
                .Select(MicronutrientItem.From));
            _hasLoaded = true;

            OnPropertiesChanged(
                nameof(Eaten), nameof(Budget), nameof(Remaining), nameof(IsOverBudget), nameof(RemainingText),
                nameof(RemainingCaption), nameof(BudgetText), nameof(EatenText), nameof(GoalText), nameof(BurnedText),
                nameof(Protein), nameof(Carbs), nameof(Fat), nameof(MacroNote), nameof(HasMacroNote),
                nameof(StepsText), nameof(StepsGoalText), nameof(StepsProgress),
                nameof(ActiveText), nameof(ActiveGoalText), nameof(ActiveProgress),
                nameof(HasSessions), nameof(PlanSummary), nameof(HasMicronutrients),
                nameof(HasEntries), nameof(LogSummary));
        }

        private async Task SetStepsAsync()
        {
            var steps = await _dialogs.PromptNumberAsync("Steps", $"Steps on {Format.LongDate(SelectedDate)}.", _summary?.Steps, "Save");
            if (steps == null) return;
            await _trackingService.SetSteps(SelectedDate, (int)Math.Round(steps.Value));
        }

        /// <summary>Opens the session to enter what was done and how it went.</summary>
        private Task LogSessionAsync(PlannedSessionItem item)
        {
            if (item.IsDone) return Task.CompletedTask;
            var day = SelectedDate;
            return _navigation.PushAsync<LogSessionViewModel>(vm => vm.Start(item.Exercise, day));
        }

        private async Task DeleteEntryAsync(EntryItem item)
        {
            if (!await _dialogs.ConfirmAsync("Delete entry", $"Remove “{item.Title}” ({item.ValueText}) from {DayTitle.ToLowerInvariant()}?", "Delete"))
                return;
            await _trackingService.DeleteEntry(item.Entry);
        }

        private async Task<EntryItem> ToItemAsync(TimeSeriesEntry entry, bool showDivider)
        {
            var time = Format.Time(entry.Timestamp);
            var note = string.IsNullOrWhiteSpace(entry.Note) ? null : entry.Note;

            switch (entry)
            {
                case IntakeEntry intake:
                    var consumable = intake.ConsumableId is { } id ? await _consumables.Get(id) : null;
                    var name = consumable?.Name ?? (intake.ConsumableId is { } missing ? _names.GetValueOrDefault(missing) : null);
                    if (consumable != null) _names[consumable.Id] = consumable.Name;
                    var subtitle = intake.AmountGrams is { } grams
                        ? $"{time} · {(consumable != null ? ConsumableItemFactory.AmountText(consumable, grams) : $"{Format.Number(grams)} g")}"
                        : time;
                    return new EntryItem(name ?? note ?? "Quick add", subtitle,
                        Format.Number(intake.CaloriesConsumed ?? 0), EntryKind.Intake, showDivider, entry);

                case ExcersizeEntry exercise:
                    var exerciseTitle = !string.IsNullOrWhiteSpace(exercise.Name) ? exercise.Name : note ?? "Exercise";
                    var exerciseSubtitle = exercise.DurationMinutes is { } minutes ? $"{time} · {minutes} min" : time;
                    return new EntryItem(exerciseTitle, exerciseSubtitle,
                        "+" + Format.Number(exercise.CaloriesBurned), EntryKind.Exercise, showDivider, entry);

                case WeightEntry weight:
                    return new EntryItem("Weight", time,
                        $"{Format.OneDecimal(weight.WeightKg)} kg", EntryKind.Weight, showDivider, entry);

                case SupplementEntry supplement:
                    var label = (await _supplements.GetAll()).FirstOrDefault(x => x.Id == supplement.SupplementId)?.DoseLabel ?? "dose";
                    return new EntryItem(note ?? "Supplement", $"{time} · {Format.Smart(supplement.Doses)} {label}",
                        string.Empty, EntryKind.Supplement, showDivider, entry);

                default:
                    return new EntryItem(note ?? "Entry", time, string.Empty, EntryKind.Intake, showDivider, entry);
            }
        }

        private static double Ratio(int? value, int? target) =>
            value is { } v && target is { } t && t > 0 ? Math.Min((double)v / t, 1) : 0;
    }
}
