using ApplicationLibrary.Foods;
using Presentation.Navigation;
using Presentation.Services;
using Presentation.Theming;
using Presentation.Utils;
using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using System.Globalization;
using Domain.Tracking;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed class ThemeOption : ViewModelBase
    {
        private bool _isSelected;

        public ThemeOption(string id, string name, string background, string surface, string accent)
        {
            Id = id;
            Name = name;
            Background = background;
            Surface = surface;
            Accent = accent;
        }

        public string Id { get; }
        public string Name { get; }

        // Preview swatches show the theme's own colours (hex), not the active theme's.
        public string Background { get; }
        public string Surface { get; }
        public string Accent { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }

    /// <summary>One editable goal. <see cref="IsManual"/>: set by hand, so the health plan leaves it alone.</summary>
    public sealed record GoalRow(GoalTargets Target, string Title, string ValueText, string Unit, bool IsManual, bool ShowDivider);

    public sealed record PlanItem(PlannedExercise Exercise, string Name, string Detail, bool IsGenerated, bool ShowDivider);

    public sealed class ProfileViewModel : ViewModelBase, IActivatable
    {
        private readonly IThemeService _themes;
        private readonly IGoalService _goals;
        private readonly IExercisePlanService _plan;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;
        private readonly IHealthPlanService _healthPlan;
        private readonly TimeProvider _clock;
        private readonly IFoodSourceSettings _foodSources;
        private bool _hasLoaded;

        public ProfileViewModel(IThemeService themes, IGoalService goals, IExercisePlanService plan,
            IDialogService dialogs, INavigationService navigation, IHealthPlanService healthPlan, IEventBus eventBus,
            IUiDispatcher dispatcher, TimeProvider clock, IFoodSourceSettings foodSources)
        {
            _clock = clock;
            _foodSources = foodSources;
            EditUsdaKeyCommand = new AsyncRelayCommand(EditUsdaKeyAsync);
            _themes = themes;
            _goals = goals;
            _plan = plan;
            _dialogs = dialogs;
            _navigation = navigation;
            _healthPlan = healthPlan;

            SetUpPlanCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<PlanSetupViewModel>(vm => vm.Start()));
            // Lives as long as the app, so subscribing once is safe. Targets change after weigh-ins.
            eventBus.Subscribe<GoalsChanged>(_ =>
            {
                if (_hasLoaded)
                    dispatcher.Post(async () => await ActivateAsync());
                return Task.CompletedTask;
            });

            SelectThemeCommand = new RelayCommand(x => _themes.SetTheme(((ThemeOption)x!).Id));
            EditGoalCommand = new AsyncRelayCommand(x => EditGoalAsync((GoalRow)x!));
            AddPlannedCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<PlannedExerciseEditorViewModel>(vm => vm.StartNew()));
            OpenPlannedCommand = new AsyncRelayCommand(x =>
                _navigation.PushAsync<PlannedExerciseEditorViewModel>(vm => vm.Edit(((PlanItem)x!).Exercise)));
            _themes.ThemeChanged += (_, _) => Refresh();
        }

        public ObservableCollection<GoalRow> Goals { get; } = new();
        public ObservableCollection<PlanItem> Plan { get; } = new();
        public bool HasPlan => Plan.Count > 0;

        public ICommand EditGoalCommand { get; }

        // Food sources
        public bool HasOwnUsdaKey => !string.IsNullOrWhiteSpace(_foodSources.UsdaApiKey);

        public string UsdaKeyText => HasOwnUsdaKey
            ? $"Your key ··{_foodSources.UsdaApiKey!.Trim()[^Math.Min(4, _foodSources.UsdaApiKey.Trim().Length)..]}"
            : "Shared demo key · about 30 searches an hour";

        public ICommand EditUsdaKeyCommand { get; }

        private async Task EditUsdaKeyAsync()
        {
            if (HasOwnUsdaKey)
            {
                var choice = await _dialogs.ChooseAsync("USDA API key", "Enter a different key", "Use the shared demo key");
                if (choice == null) return;
                if (choice == "Use the shared demo key")
                {
                    _foodSources.UsdaApiKey = null;
                    OnPropertiesChanged(nameof(HasOwnUsdaKey), nameof(UsdaKeyText));
                    return;
                }
            }

            var key = await _dialogs.PromptTextAsync("USDA API key",
                "Raw ingredients come from USDA FoodData Central. Get a free key at fdc.nal.usda.gov/api-key-signup and paste it here.",
                accept: "Save");
            if (string.IsNullOrWhiteSpace(key)) return;
            _foodSources.UsdaApiKey = key.Trim();
            OnPropertiesChanged(nameof(HasOwnUsdaKey), nameof(UsdaKeyText));
        }
        public ICommand SetUpPlanCommand { get; }

        // Health plan summary
        public bool HasHealthPlan { get; private set; }
        public string PlanSummary { get; private set; } = string.Empty;
        public string PlanDetail { get; private set; } = string.Empty;
        public string PlanProgress { get; private set; } = string.Empty;
        public bool HasPlanProgress => PlanProgress.Length > 0;
        public string PlanButtonText => HasHealthPlan ? "Rebuild plan" : "Set up my plan";
        public ICommand AddPlannedCommand { get; }
        public ICommand OpenPlannedCommand { get; }

        public IList<string> AppearanceOptions { get; } = new[] { "System", "Light", "Dark" };

        public int AppearanceIndex
        {
            get => (int)_themes.Appearance;
            set
            {
                if (value < 0 || value == (int)_themes.Appearance) return;
                _themes.SetAppearance((AppearanceMode)value);
                OnPropertyChanged();
            }
        }

        public ObservableCollection<ThemeOption> Themes { get; } = new();

        public ICommand SelectThemeCommand { get; }

        public async Task ActivateAsync()
        {
            Refresh();
            await LoadHealthPlanAsync();
            await LoadGoalsAsync();
            var plan = await _plan.GetPlanAsync();
            // Show this week's numbers (progression applied); the editor still gets the stored session.
            Plan.Replace(plan.Select((x, i) => new PlanItem(x, x.Name,
                $"{PlanText.Days(x)} · {PlanText.Detail(x.AsOf(_clock.Today()))}", x.IsGenerated, i < plan.Count - 1)));
            OnPropertyChanged(nameof(HasPlan));
            _hasLoaded = true;
        }

        private async Task LoadHealthPlanAsync()
        {
            var progress = await _healthPlan.GetProgressAsync();
            HasHealthPlan = progress.HasPlan;
            PlanSummary = PlanDetail = PlanProgress = string.Empty;
            if (HasHealthPlan)
            {
                var change = progress.PlannedWeeklyChangeKg ?? 0;
                PlanSummary = !progress.Goals.HasTarget(GoalTargets.Calories) ? "Tracking calories without a target"
                    : $"{Format.Number(progress.Goals.CaloriesPerDay)} kcal a day" + (change switch
                {
                    < 0 => $" · about {Format.Smart(-change)} kg less a week",
                    > 0 => $" · about {Format.Smart(change)} kg more a week",
                    _ => string.Empty,
                });
                if (progress.CurrentWeightKg is { } weight && progress.TargetWeightKg is { } target)
                    PlanDetail = $"{Format.Smart(weight)} kg → {Format.Smart(target)} kg"
                        + (progress.EstimatedTargetDate is { } eta ? $" · there around {eta.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}" : string.Empty);

                var parts = new List<string>();
                if (progress.ActualWeeklyChangeKg is { } actual)
                    parts.Add($"Last 4 weeks: {Format.SignedOneDecimal(actual)} kg a week");
                if (progress.SessionsPlanned > 0)
                    parts.Add($"{progress.SessionsDone} of {progress.SessionsPlanned} sessions done");
                PlanProgress = string.Join(" · ", parts);
            }
            OnPropertiesChanged(nameof(HasHealthPlan), nameof(PlanSummary), nameof(PlanDetail), nameof(PlanProgress), nameof(HasPlanProgress), nameof(PlanButtonText));
        }

        private async Task LoadGoalsAsync()
        {
            var goals = await _goals.GetGoalsAsync();
            Goals.Replace(UserGoals.Each.Select((target, i) =>
            {
                var (title, unit) = PlanSetupText.Describe(target);
                // "Manual" only means something once a plan could overwrite the value.
                return new GoalRow(target, title, goals.HasTarget(target) ? $"{Format.Number(goals.Get(target))} {unit}" : "No target", unit,
                    HasHealthPlan && goals.IsLocked(target), i < UserGoals.Each.Count - 1);
            }));
        }

        private async Task EditGoalAsync(GoalRow row)
        {
            const string SetByHand = "Set my own value", UsePlan = "Let the plan set it", NoTarget = "Track without a target";
            var goals = await _goals.GetGoalsAsync();
            var options = new List<string> { SetByHand };
            if (goals.HasTarget(row.Target)) options.Add(NoTarget);
            if (row.IsManual) options.Add(UsePlan);
            var choice = await _dialogs.ChooseAsync(row.Title, options.ToArray());
            if (choice == UsePlan)
            {
                await _healthPlan.SetLockAsync(row.Target, locked: false);
                await ActivateAsync();
                return;
            }
            if (choice == NoTarget)
            {
                await _goals.RemoveTargetAsync(row.Target);
                await LoadGoalsAsync();
                return;
            }
            if (choice != SetByHand) return;

            var message = HasHealthPlan ? $"Your own target in {row.Unit}. The plan won't change it until you hand it back." : $"Goal in {row.Unit}.";
            var value = await _dialogs.PromptNumberAsync(row.Title, message, goals.Get(row.Target), "Save");
            if (value == null) return;

            if (HasHealthPlan)
            {
                // Locks the target so recalculations keep it.
                await _goals.OverrideAsync(row.Target, Math.Round(value.Value));
            }
            else
            {
                goals.Set(row.Target, Math.Round(value.Value));
                goals.WithoutTarget &= ~row.Target;
                await _goals.SaveGoalsAsync(goals);
            }
            await LoadGoalsAsync();
        }

        private void Refresh()
        {
            Themes.Replace(_themes.Themes.Select(theme =>
                new ThemeOption(theme.Id, theme.Name, theme.Background, theme.Surface, theme.Accent)
                {
                    IsSelected = theme.Id == _themes.CurrentThemeId
                }));
            OnPropertyChanged(nameof(AppearanceIndex));
        }
    }
}
