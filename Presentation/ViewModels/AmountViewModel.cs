using Presentation.Navigation;
using Presentation.Utils;
using Domain.Foods;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>One unit to choose from: "cup · 81 g".</summary>
    public sealed class MeasureOption : ViewModelBase
    {
        private bool _isSelected;

        public MeasureOption(Measure measure)
        {
            Measure = measure;
            Detail = measure.Kind == MeasureKind.Weight && measure.Name == Measures.GramsName
                ? string.Empty
                : $"{Format.Smart(measure.Grams)} g";
        }

        public Measure Measure { get; }
        public string Name => Measure.Name;
        public string Detail { get; }
        public bool HasDetail => Detail.Length > 0;
        public string Label => HasDetail ? $"{Name} · {Detail}" : Name;
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    }

    /// <summary>
    /// Confirmation popup before a food or meal is added: its name and picture, and how much — a number and a unit
    /// (grams, cups, tablespoons, a serving, part of the package, a portion…), with the weight and calories it comes to.
    /// Hands the amount on and closes; nothing happens when it is closed another way.
    /// </summary>
    public sealed class AmountViewModel : ViewModelBase
    {
        private readonly INavigationService _navigation;

        private Consumable? _consumable;
        private Func<Amount, decimal, Task>? _onChosen;
        private MeasureOption? _selected;
        private string _quantity = string.Empty;
        private string? _error;
        private string _acceptText = "Add";

        public AmountViewModel(INavigationService navigation)
        {
            _navigation = navigation;
            SelectUnitCommand = new RelayCommand(x => SelectUnit((MeasureOption)x!));
            AcceptCommand = new AsyncRelayCommand(AcceptAsync);
            BackCommand = new AsyncRelayCommand(_navigation.ClosePopupAsync);
        }

        public string Title => _consumable?.Name ?? string.Empty;

        /// <summary>The product picture (e.g. from Open Food Facts); empty when there is none.</summary>
        public string ImageUri => _consumable?.ImageUri ?? string.Empty;
        public bool HasImage => Uri.TryCreate(ImageUri, UriKind.Absolute, out _);

        /// <summary>Brand or description, e.g. "Alpro".</summary>
        public string Description => _consumable?.Description?.Trim() ?? string.Empty;
        public bool HasDescription => Description.Length > 0;

        public string Subtitle => _consumable switch
        {
            Meal => "Meal",
            Food { Kind: FoodKind.Raw } => "Raw ingredient",
            Food { Kind: FoodKind.Packaged } => "Packaged food",
            _ => string.Empty,
        };

        public string AcceptText { get => _acceptText; private set => SetProperty(ref _acceptText, value); }

        /// <summary>Household and package units first (servings, cups…), then weights and volumes.</summary>
        public ObservableCollection<MeasureOption> Portions { get; } = new();
        public ObservableCollection<MeasureOption> Units { get; } = new();
        public bool HasPortions => Portions.Count > 0;

        public MeasureOption? SelectedUnit => _selected;

        public string Quantity
        {
            get => _quantity;
            set
            {
                if (!SetProperty(ref _quantity, value ?? string.Empty)) return;
                Error = null;
                RefreshPreview();
            }
        }

        public string UnitText => _selected == null ? string.Empty : Measures.Plural(_selected.Name, Parse.Quantity(Quantity) ?? 1);

        /// <summary>"121 g · 459 kcal · 16 g protein".</summary>
        public string PreviewText { get; private set; } = string.Empty;

        /// <summary>Why volumes aren't offered, when they aren't.</summary>
        public string VolumeHint => _consumable is Food { DensityGramsPerMl: null } food
            ? food.Kind == FoodKind.Raw
                ? "No cup or spoon sizes are known for this food. Edit it under Food › My foods to add what a cup weighs."
                : "To measure by cups or spoons, add what a cup weighs under Food › My foods."
            : string.Empty;

        public bool HasVolumeHint => VolumeHint.Length > 0;

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand SelectUnitCommand { get; }
        public ICommand AcceptCommand { get; }
        public ICommand BackCommand { get; }

        /// <param name="initial">The amount to start from (e.g. when editing an ingredient); otherwise a serving or portion, or 100 g.</param>
        /// <param name="onChosen">Runs after this page has closed, with the amount as entered and its weight in grams.</param>
        public void Start(Consumable consumable, string accept, Func<Amount, decimal, Task> onChosen, Amount? initial = null)
        {
            _consumable = consumable;
            _onChosen = onChosen;
            AcceptText = accept;

            var all = consumable.Measures.Select(x => new MeasureOption(x)).ToList();
            Portions.Replace(all.Where(x => x.Measure.Kind == MeasureKind.Count));
            Units.Replace(all.Where(x => x.Measure.Kind != MeasureKind.Count));

            MeasureOption? start;
            decimal quantity;
            if (initial != null && all.FirstOrDefault(x => string.Equals(x.Name, initial.Unit, StringComparison.OrdinalIgnoreCase)) is { } match)
            {
                start = match;
                quantity = initial.Quantity;
            }
            else
            {
                start = Portions.FirstOrDefault(x => x.Name is not (Measures.PackageName or Measures.WholeRecipeName));
                quantity = 1;
                if (start == null)
                {
                    start = Units.First(x => x.Name == Measures.GramsName);
                    quantity = Math.Round(consumable.DefaultAmountGrams ?? 100);
                }
            }

            Select(start);
            _quantity = InputFor(quantity);
            Error = null;
            OnPropertiesChanged(nameof(Title), nameof(Subtitle), nameof(ImageUri), nameof(HasImage), nameof(Description), nameof(HasDescription), nameof(HasPortions), nameof(Quantity), nameof(VolumeHint), nameof(HasVolumeHint));
            RefreshPreview();
        }

        /// <summary>Thirds don't fit in two decimals: "1/3", "1 2/3"; everything else as a decimal.</summary>
        private static string InputFor(decimal quantity)
        {
            var whole = Math.Floor(quantity);
            var thirds = Math.Round((quantity - whole) * 3, 3);
            if (thirds is 1 or 2) return whole == 0 ? $"{(int)thirds}/3" : $"{(int)whole} {(int)thirds}/3";
            return Format.Input(quantity);
        }

        private void Select(MeasureOption option)
        {
            if (_selected != null) _selected.IsSelected = false;
            _selected = option;
            option.IsSelected = true;
            OnPropertyChanged(nameof(SelectedUnit));
        }

        private void SelectUnit(MeasureOption option)
        {
            if (option == _selected) return;
            var grams = CurrentGrams();
            Select(option);

            // Weights convert what's there (100 g → 3.53 oz); other units start from one (a cup, a serving).
            _quantity = option.Measure.Kind == MeasureKind.Weight && grams is { } g
                ? Format.Input(Math.Round(g / option.Measure.Grams, option.Measure.Grams >= 100 ? 2 : 1))
                : "1";
            Error = null;
            OnPropertyChanged(nameof(Quantity));
            RefreshPreview();
        }

        private decimal? CurrentGrams() => _selected != null && Parse.Quantity(Quantity) is { } quantity ? quantity * _selected.Measure.Grams : null;

        private void RefreshPreview()
        {
            if (_consumable == null || CurrentGrams() is not { } grams)
            {
                PreviewText = "Enter an amount, e.g. 1, 0.5 or 1/2.";
            }
            else
            {
                var n = _consumable.GetNutrition(grams);
                var weight = _selected!.Name == Measures.GramsName ? string.Empty : $"{Format.Smart(grams)} g · ";
                PreviewText = $"{weight}{Format.Number(n.Calories)} kcal · {Format.Smart(n.Protein)} g protein · " +
                              $"{Format.Smart(n.Carbs)} g carbs · {Format.Smart(n.Fat)} g fat";
            }
            OnPropertiesChanged(nameof(PreviewText), nameof(UnitText));
        }

        private async Task AcceptAsync()
        {
            if (_consumable == null || _onChosen == null || _selected == null) return;
            if (Parse.Quantity(Quantity) is not { } quantity)
            {
                Error = "Enter an amount, e.g. 1, 0.5 or 1/2.";
                return;
            }

            var grams = quantity * _selected.Measure.Grams;
            if (grams > 100_000)
            {
                Error = "That's more than 100 kg.";
                return;
            }

            var onChosen = _onChosen;
            _onChosen = null; // once only, even on a double tap
            await _navigation.ClosePopupAsync();
            await onChosen(new Amount(quantity, _selected.Name), Math.Round(grams, 2));
        }
    }
}
