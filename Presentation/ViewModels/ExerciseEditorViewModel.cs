using Presentation.Navigation;
using Presentation.Utils;
using ApplicationLibrary.HealthPlan;
using Domain.Health;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>Adds the user's own exercise to the library (as a favourite, so plans use it).</summary>
    public sealed class ExerciseEditorViewModel : ViewModelBase
    {
        private readonly IExerciseLibraryService _library;
        private readonly INavigationService _navigation;

        private string _name = string.Empty, _met = string.Empty;
        private int _category;
        private string? _error;

        public ExerciseEditorViewModel(IExerciseLibraryService library, INavigationService navigation)
        {
            _library = library;
            _navigation = navigation;

            MuscleChips = new ObservableCollection<ChipItem>(
                new[] { MuscleGroups.Legs, MuscleGroups.Glutes, MuscleGroups.Back, MuscleGroups.Chest, MuscleGroups.Shoulders, MuscleGroups.Arms, MuscleGroups.Core, MuscleGroups.FullBody }
                    .Select(g => new ChipItem(g == MuscleGroups.FullBody ? "Full body" : g.ToString(), (int)g)));
            EquipmentChips = new ObservableCollection<ChipItem>(PlanSetupText.EquipmentChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            StressChips = new ObservableCollection<ChipItem>(PlanSetupText.LimitationChoices
                .Select(x => new ChipItem(x.Value == Limitations.HighImpact ? "High impact" : x.Label, (int)x.Value)));
            ToggleChipCommand = new RelayCommand(x => ((ChipItem)x!).IsSelected = !((ChipItem)x!).IsSelected);
            SaveCommand = new AsyncRelayCommand(SaveAsync);
        }

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public IList<string> Categories => PlanSetupText.CategoryLabels;
        public int Category { get => _category; set { if (SetProperty(ref _category, value)) OnPropertyChanged(nameof(MetPlaceholder)); } }
        public ObservableCollection<ChipItem> MuscleChips { get; }
        public ObservableCollection<ChipItem> EquipmentChips { get; }
        public ObservableCollection<ChipItem> StressChips { get; }
        public string Met { get => _met; set => SetProperty(ref _met, value); }
        public string MetPlaceholder => Format.Smart(ExerciseDefinition.DefaultMet(PlanSetupText.CategoryAt(Category)));

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand ToggleChipCommand { get; }
        public ICommand SaveCommand { get; }

        public void StartNew(ExerciseCategory category)
        {
            Name = Met = string.Empty;
            Category = Array.IndexOf(PlanSetupText.Categories, category);
            foreach (var chip in MuscleChips.Concat(EquipmentChips).Concat(StressChips)) chip.IsSelected = false;
            Error = null;
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "Give the exercise a name."; return; }
            var groups = MuscleChips.Where(x => x.IsSelected).Aggregate(MuscleGroups.None, (g, x) => g | (MuscleGroups)x.Value);
            if (groups == MuscleGroups.None) { Error = "Pick at least one body area."; return; }
            decimal? met = null;
            if (!string.IsNullOrWhiteSpace(Met) && (met = Parse.PositiveDecimal(Met)) == null) { Error = "Intensity (MET) must be a positive number."; return; }

            var category = PlanSetupText.CategoryAt(Category);
            var exercise = new ExerciseDefinition(Guid.NewGuid(), Name, category, groups, met ?? ExerciseDefinition.DefaultMet(category))
            {
                IsFavourite = true,
                Equipment = (Equipment)EquipmentChips.Where(x => x.IsSelected).Aggregate(0, (f, x) => f | x.Value),
                Stresses = (Limitations)StressChips.Where(x => x.IsSelected).Aggregate(0, (f, x) => f | x.Value),
                DefaultSets = category == ExerciseCategory.Strength ? 3 : null,
                DefaultReps = category == ExerciseCategory.Strength ? 10 : null,
                DefaultMinutes = category == ExerciseCategory.Strength ? null : 30,
            };
            await _library.SaveAsync(exercise);
            await _navigation.PopAsync();
        }
    }
}
