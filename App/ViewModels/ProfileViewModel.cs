using App.Navigation;
using App.Services;
using App.Theming;
using App.Utils;
using App.Views;
using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using System.Globalization;
using Domain.Tracking;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace App.ViewModels
{
    public sealed class ThemeOption : ViewModelBase
    {
        private bool _isSelected;

        public ThemeOption(string id, string name, Color background, Color surface, Color accent)
        {
            Id = id;
            Name = name;
            Background = background;
            Surface = surface;
            Accent = accent;
        }

        public string Id { get; }
        public string Name { get; }

        // Preview swatches show the theme's own colours, not the active theme's.
        public Color Background { get; }
        public Color Surface { get; }
        public Color Accent { get; }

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
        private bool _hasLoaded;

        public ProfileViewModel(IThemeService themes, IGoalService goals, IExercisePlanService plan,
            IDialogService dialogs, INavigationService navigation, IHealthPlanService healthPlan, IEventBus eventBus)
        {
            _themes = themes;
            _goals = goals;
            _plan = plan;
            _dialogs = dialogs;
            _navigation = navigation;
            _healthPlan = healthPlan;

            SetUpPlanCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<PlanSetupPage, PlanSetupViewModel>(vm => vm.Start()));
            // Lives as long as the app, so subscribing once is safe. Targets change after weigh-ins.
            eventBus.Subscribe<GoalsChanged>(_ =>
            {
                if (_hasLoaded)
                    MainThread.BeginInvokeOnMainThread(async () => await ActivateAsync());
                return Task.CompletedTask;
            });

            SelectThemeCommand = new RelayCommand(x => _themes.SetTheme(((ThemeOption)x!).Id));
            EditGoalCommand = new AsyncRelayCommand(x => EditGoalAsync((GoalRow)x!));
            AddPlannedCommand = new AsyncRelayCommand(() =>
                _navigation.PushAsync<PlannedExercisePage, PlannedExerciseEditorViewModel>(vm => vm.StartNew()));
            OpenPlannedCommand = new AsyncRelayCommand(x =>
                _navigation.PushAsync<PlannedExercisePage, PlannedExerciseEditorViewModel>(vm => vm.Edit(((PlanItem)x!).Exercise)));
            _themes.ThemeChanged += (_, _) => Refresh();
        }

        public ObservableCollection<GoalRow> Goals { get; } = new();
        public ObservableCollection<PlanItem> Plan { get; } = new();
        public bool HasPlan => Plan.Count > 0;

        public ICommand EditGoalCommand { get; }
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
                $"{PlanText.Days(x)} · {PlanText.Detail(x.AsOf(DateTime.Today))}", x.IsGenerated, i < plan.Count - 1)));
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
                PlanSummary = $"{Format.Number(progress.Goals.CaloriesPerDay)} kcal a day" + (change switch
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
                return new GoalRow(target, title, $"{Format.Number(goals.Get(target))} {unit}", unit,
                    HasHealthPlan && goals.IsLocked(target), i < UserGoals.Each.Count - 1);
            }));
        }

        private async Task EditGoalAsync(GoalRow row)
        {
            const string SetByHand = "Set my own value", UsePlan = "Let the plan set it";
            if (row.IsManual)
            {
                var choice = await _dialogs.ChooseAsync(row.Title, SetByHand, UsePlan);
                if (choice == UsePlan)
                {
                    await _healthPlan.SetLockAsync(row.Target, locked: false);
                    await ActivateAsync();
                    return;
                }
                if (choice != SetByHand) return;
            }

            var goals = await _goals.GetGoalsAsync();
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
                await _goals.SaveGoalsAsync(goals);
            }
            await LoadGoalsAsync();
        }

        private void Refresh()
        {
            var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
            Themes.Replace(_themes.Themes.Select(theme =>
            {
                var palette = theme.Create(dark);
                return new ThemeOption(
                    theme.Id,
                    theme.DisplayName,
                    (Color)palette[ThemeKeys.Bg],
                    (Color)palette[ThemeKeys.Surface],
                    (Color)palette[ThemeKeys.Accent])
                {
                    IsSelected = theme.Id == _themes.CurrentTheme.Id
                };
            }));
            OnPropertyChanged(nameof(AppearanceIndex));
        }
    }
}
