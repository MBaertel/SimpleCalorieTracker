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
        private int _category, _mobilityKind = FullSession;
        private bool _isPosture;
        private string? _error;

        public ExerciseEditorViewModel(IExerciseLibraryService library, INavigationService navigation)
        {
            _library = library;
            _navigation = navigation;

            MuscleChips = new ObservableCollection<ChipItem>(
                new[] { MuscleGroups.Legs, MuscleGroups.Glutes, MuscleGroups.Back, MuscleGroups.Chest, MuscleGroups.Shoulders, MuscleGroups.Arms, MuscleGroups.Core, MuscleGroups.FullBody }
                    .Select(g => new ChipItem(g == MuscleGroups.FullBody ? "Full body" : g.ToString(), (int)g)));
            EquipmentChips = new ObservableCollection<ChipItem>(PlanSetupText.EquipmentChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            StretchChips = new ObservableCollection<ChipItem>(PlanSetupText.StretchChoices.Select(x => new ChipItem(x.Label, (int)x.Value)));
            StressChips = new ObservableCollection<ChipItem>(PlanSetupText.LimitationChoices
                .Select(x => new ChipItem(x.Value == Limitations.HighImpact ? "High impact" : x.Label, (int)x.Value)));
            ToggleChipCommand = new RelayCommand(x => ((ChipItem)x!).IsSelected = !((ChipItem)x!).IsSelected);
            SaveCommand = new AsyncRelayCommand(SaveAsync);
        }

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public IList<string> Categories => PlanSetupText.CategoryLabels;
        public int Category
        {
            get => _category;
            set { if (SetProperty(ref _category, value)) OnPropertiesChanged(nameof(MetPlaceholder), nameof(IsMobility), nameof(CanBePosture), nameof(WorksLabel)); }
        }
        private ExerciseCategory CategoryValue => PlanSetupText.CategoryAt(Category);
        public bool IsMobility => CategoryValue == ExerciseCategory.Mobility;
        public string WorksLabel => IsMobility ? "Works (optional)" : "Works";

        /// <summary>For mobility: the areas it stretches.</summary>
        public ObservableCollection<ChipItem> StretchChips { get; }
        /// <summary>For mobility: a short stretch (added after strength work) or a full session (on mobility days).</summary>
        public IList<string> MobilityKinds { get; } = new[] { "Short stretch", "Full session" };
        private const int ShortStretch = 0, FullSession = 1;
        public int MobilityKind { get => _mobilityKind; set { if (SetProperty(ref _mobilityKind, value)) OnPropertyChanged(nameof(MobilityHint)); } }
        public string MobilityHint => MobilityKind == ShortStretch
            ? $"{ExercisePlanGenerator.StretchMinutes} min. Plans add stretches for these areas after strength work."
            : "30 min. Plans can use it on mobility days.";

        /// <summary>Upper back or core work that helps posture (plans with a posture goal start strength days with one).</summary>
        public bool CanBePosture => CategoryValue != ExerciseCategory.Cardio;
        public bool IsPosture { get => _isPosture; set => SetProperty(ref _isPosture, value); }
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
            MobilityKind = FullSession;
            IsPosture = false;
            foreach (var chip in MuscleChips.Concat(EquipmentChips).Concat(StressChips).Concat(StretchChips)) chip.IsSelected = false;
            Error = null;
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "Give the exercise a name."; return; }
            var groups = MuscleChips.Where(x => x.IsSelected).Aggregate(MuscleGroups.None, (g, x) => g | (MuscleGroups)x.Value);
            var stretches = IsMobility ? StretchChips.Where(x => x.IsSelected).Aggregate(MobilityAreas.None, (a, x) => a | (MobilityAreas)x.Value) : MobilityAreas.None;
            if (groups == MuscleGroups.None && stretches == MobilityAreas.None)
            {
                Error = IsMobility ? "Pick at least one area it stretches or works." : "Pick at least one body area.";
                return;
            }
            decimal? met = null;
            if (!string.IsNullOrWhiteSpace(Met) && (met = Parse.PositiveDecimal(Met)) == null) { Error = "Intensity (MET) must be a positive number."; return; }

            var category = CategoryValue;
            var exercise = new ExerciseDefinition(Guid.NewGuid(), Name, category, groups, met ?? ExerciseDefinition.DefaultMet(category))
            {
                IsFavourite = true,
                Equipment = (Equipment)EquipmentChips.Where(x => x.IsSelected).Aggregate(0, (f, x) => f | x.Value),
                Stresses = (Limitations)StressChips.Where(x => x.IsSelected).Aggregate(0, (f, x) => f | x.Value),
                Stretches = stretches,
                IsPosture = CanBePosture && IsPosture,
                DefaultSets = category == ExerciseCategory.Strength ? 3 : null,
                DefaultReps = category == ExerciseCategory.Strength ? 10 : null,
                DefaultMinutes = category == ExerciseCategory.Strength ? null
                    : IsMobility && MobilityKind == ShortStretch ? ExercisePlanGenerator.StretchMinutes : 30,
            };
            await _library.SaveAsync(exercise);
            await _navigation.PopAsync();
        }
    }
}
