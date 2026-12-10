using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.ExercisePlan;
using Domain.Tracking;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed class DayToggle : ViewModelBase
    {
        private bool _isSelected;

        public DayToggle(DayOfWeek day, int index)
        {
            Day = day;
            Index = index;
            Label = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(day);
        }

        public DayOfWeek Day { get; }
        /// <summary>Position in the week as displayed (the culture's first day is 0).</summary>
        public int Index { get; }
        public string Label { get; }
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    }

    public sealed class PlannedExerciseEditorViewModel : ViewModelBase
    {
        private const int Cardio = 0, Strength = 1;

        private readonly IExercisePlanService _plan;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;

        private PlannedExercise? _existing;
        private int _kind;
        private string _name = string.Empty, _minutes = string.Empty, _calories = string.Empty;
        private string _sets = string.Empty, _reps = string.Empty, _weight = string.Empty;
        private string? _error;

        public PlannedExerciseEditorViewModel(IExercisePlanService plan, IDialogService dialogs, INavigationService navigation)
        {
            _plan = plan;
            _dialogs = dialogs;
            _navigation = navigation;

            var first = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            Days = new ObservableCollection<DayToggle>(Enumerable.Range(0, 7).Select(i => new DayToggle((DayOfWeek)((first + i) % 7), i)));

            ToggleDayCommand = new RelayCommand(x => ((DayToggle)x!).IsSelected = !((DayToggle)x!).IsSelected);
            SaveCommand = new AsyncRelayCommand(SaveAsync);
            DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        }

        public string Title => _existing == null ? "Plan exercise" : "Edit exercise";
        public bool IsExisting => _existing != null;

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public ObservableCollection<DayToggle> Days { get; }

        public IList<string> Kinds { get; } = new[] { "Cardio", "Strength" };
        public int Kind { get => _kind; set { if (SetProperty(ref _kind, value)) OnPropertiesChanged(nameof(IsCardio), nameof(IsStrength)); } }
        public bool IsCardio => Kind == Cardio;
        public bool IsStrength => Kind == Strength;

        public string Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }
        public string Calories { get => _calories; set => SetProperty(ref _calories, value); }
        public string Sets { get => _sets; set => SetProperty(ref _sets, value); }
        public string Reps { get => _reps; set => SetProperty(ref _reps, value); }
        public string Weight { get => _weight; set => SetProperty(ref _weight, value); }

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand ToggleDayCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }

        public void StartNew()
        {
            _existing = null;
            Name = Minutes = Calories = Sets = Reps = Weight = string.Empty;
            Kind = Cardio;
            foreach (var day in Days) day.IsSelected = false;
            Refresh();
        }

        public void Edit(PlannedExercise exercise)
        {
            _existing = exercise;
            Name = exercise.Name;
            Kind = exercise.Sets != null || exercise.Reps != null ? Strength : Cardio;
            Minutes = Format.Input(exercise.DurationMinutes);
            Calories = Format.Input(exercise.EstimatedCalories);
            Sets = Format.Input(exercise.Sets);
            Reps = Format.Input(exercise.Reps);
            Weight = Format.Input(exercise.WeightKg);
            foreach (var day in Days) day.IsSelected = exercise.Days.Contains(day.Day);
            Refresh();
        }

        private void Refresh()
        {
            Error = null;
            OnPropertiesChanged(nameof(Title), nameof(IsExisting));
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "Give the exercise a name."; return; }
            var days = Days.Where(x => x.IsSelected).Select(x => x.Day).ToList();
            if (days.Count == 0) { Error = "Pick at least one day."; return; }

            int? OptionalInt(string text, out bool ok) { ok = true; if (string.IsNullOrWhiteSpace(text)) return null; var v = Parse.PositiveInt(text); ok = v != null; return v; }
            decimal? OptionalDecimal(string text, out bool ok) { ok = true; if (string.IsNullOrWhiteSpace(text)) return null; var v = Parse.NonNegativeDecimal(text); ok = v != null; return v; }

            // Keep the link to the library; once edited by hand the session is the user's, so a plan rebuild keeps it.
            var exercise = new PlannedExercise(_existing?.Id ?? Guid.NewGuid(), Name, days) { ExerciseId = _existing?.ExerciseId, Progression = _existing?.Progression };
            bool ok1, ok2, ok3;
            if (IsCardio)
            {
                exercise.DurationMinutes = OptionalInt(Minutes, out ok1);
                exercise.EstimatedCalories = OptionalDecimal(Calories, out ok2);
                if (!ok1 || !ok2) { Error = "Minutes and calories must be positive numbers."; return; }
            }
            else
            {
                exercise.Sets = OptionalInt(Sets, out ok1);
                exercise.Reps = OptionalInt(Reps, out ok2);
                exercise.WeightKg = OptionalDecimal(Weight, out ok3);
                exercise.EstimatedCalories = OptionalDecimal(Calories, out var ok4);
                if (!ok1 || !ok2 || !ok3 || !ok4) { Error = "Sets, reps, weight and calories must be positive numbers."; return; }
            }

            await _plan.SaveAsync(exercise);
            await _navigation.PopAsync();
        }

        private async Task DeleteAsync()
        {
            if (_existing == null) return;
            if (!await _dialogs.ConfirmAsync("Remove from plan", $"Remove “{_existing.Name}” from your plan? Logged sessions stay.", "Remove")) return;
            await _plan.DeleteAsync(_existing.Id);
            await _navigation.PopAsync();
        }
    }
}
