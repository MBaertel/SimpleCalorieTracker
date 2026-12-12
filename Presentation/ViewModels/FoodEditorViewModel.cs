using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Domain.Types;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>
    /// Create or edit a food from its nutrition label (values per 100 g): a packaged product (barcode, package size)
    /// or a raw ingredient. Both can say what a cup weighs, so amounts can be given by volume.
    /// </summary>
    public sealed class FoodEditorViewModel : ViewModelBase
    {
        private readonly IConsumableRepository _consumables;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;

        private Food? _existing;
        private Func<Food, Task>? _onSaved;
        private string _name = string.Empty, _description = string.Empty, _barcode = string.Empty;
        private string _servingLabel = string.Empty, _servingGrams = string.Empty;
        private string _calories = string.Empty, _protein = string.Empty, _carbs = string.Empty, _fat = string.Empty;
        private string _sugar = string.Empty, _fiber = string.Empty, _salt = string.Empty;
        private string _packageGrams = string.Empty, _cupGrams = string.Empty;
        private int _kindIndex;
        private string? _error;

        public FoodEditorViewModel(IConsumableRepository consumables, IDialogService dialogs, INavigationService navigation)
        {
            _consumables = consumables;
            _dialogs = dialogs;
            _navigation = navigation;

            SaveCommand = new AsyncRelayCommand(SaveAsync);
            DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => _existing != null);
        }

        public string Title => _existing == null ? "Create food" : "Edit food";
        public bool IsExisting => _existing != null;

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string Description { get => _description; set => SetProperty(ref _description, value); }
        public string Barcode { get => _barcode; set => SetProperty(ref _barcode, value); }
        public string ServingLabel { get => _servingLabel; set => SetProperty(ref _servingLabel, value); }
        public string ServingGrams { get => _servingGrams; set => SetProperty(ref _servingGrams, value); }

        public IList<string> Kinds { get; } = new[] { "Packaged food", "Raw ingredient" };

        public int KindIndex
        {
            get => _kindIndex;
            set
            {
                if (SetProperty(ref _kindIndex, Math.Clamp(value, 0, 1))) OnPropertiesChanged(nameof(IsPackaged), nameof(KindHint));
            }
        }

        public bool IsPackaged => KindIndex == (int)FoodKind.Packaged;

        public string KindHint => IsPackaged
            ? "A product with a label. With the package size you can log part of a package (½, ⅓…)."
            : "A basic ingredient such as flour, an egg or milk.";

        /// <summary>Net weight of the package in grams (optional).</summary>
        public string PackageGrams { get => _packageGrams; set => SetProperty(ref _packageGrams, value); }

        /// <summary>What one cup (236.6 ml) weighs, in grams: gives the density for cups, spoons and ml (optional).</summary>
        public string CupGrams { get => _cupGrams; set => SetProperty(ref _cupGrams, value); }
        public string Calories { get => _calories; set => SetProperty(ref _calories, value); }
        public string Protein { get => _protein; set => SetProperty(ref _protein, value); }
        public string Carbs { get => _carbs; set => SetProperty(ref _carbs, value); }
        public string Fat { get => _fat; set => SetProperty(ref _fat, value); }
        public string Sugar { get => _sugar; set => SetProperty(ref _sugar, value); }
        public string Fiber { get => _fiber; set => SetProperty(ref _fiber, value); }
        public string Salt { get => _salt; set => SetProperty(ref _salt, value); }

        public string? Error
        {
            get => _error;
            private set
            {
                if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError));
            }
        }

        public bool HasError => !string.IsNullOrEmpty(Error);

        /// <summary>Known micronutrients (e.g. from a scanned product) are kept when editing; the form only covers macros.</summary>
        public string MicronutrientNote => _existing?.NutritionPer100g.Micronutrients is { IsEmpty: false } micros
            ? $"Also has data for {micros.Values.Count} micronutrient{(micros.Values.Count == 1 ? "" : "s")}, kept as is."
            : string.Empty;

        /// <summary>Household measures from the USDA database, kept as they are.</summary>
        public string PortionsNote => _existing is { Portions.Count: > 0 } food
            ? "Also measured as: " + string.Join(", ", food.Portions.Select(x => $"{x.Label} ({Format.Smart(x.Grams)} g)")) + "."
            : string.Empty;

        public bool HasPortionsNote => PortionsNote.Length > 0;

        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }

        /// <param name="onSaved">Runs after the page has closed, e.g. to log the new food.</param>
        public void StartNew(string? barcode = null, Func<Food, Task>? onSaved = null)
        {
            _existing = null;
            _onSaved = onSaved;
            Barcode = barcode ?? string.Empty;
            KindIndex = (int)FoodKind.Packaged;
            Refresh();
        }

        public void Edit(Food food)
        {
            _existing = food;
            _onSaved = null;
            var n = food.NutritionPer100g;
            Name = food.Name;
            Description = food.Description ?? string.Empty;
            Barcode = food.Barcode ?? string.Empty;
            ServingLabel = food.Serving?.Label ?? string.Empty;
            ServingGrams = Format.Input(food.Serving?.Grams);
            KindIndex = (int)food.Kind;
            PackageGrams = Format.Input(food.PackageGrams);
            CupGrams = food.DensityGramsPerMl is { } density ? Format.Input(Math.Round(density * CupMilliliters, 1)) : string.Empty;
            Calories = Format.Input(n.Calories);
            Protein = Format.Input(n.Protein);
            Carbs = Format.Input(n.Carbs);
            Fat = Format.Input(n.Fat);
            Sugar = Format.Input(n.Sugar);
            Fiber = Format.Input(n.Fiber);
            Salt = Format.Input(n.Salt);
            Refresh();
        }

        private void Refresh()
        {
            Error = null;
            OnPropertiesChanged(nameof(Title), nameof(IsExisting), nameof(MicronutrientNote), nameof(PortionsNote), nameof(HasPortionsNote));
            ((AsyncRelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        }

        private async Task SaveAsync()
        {
            var food = Validate();
            if (food == null) return;

            var saved = _existing == null
                ? await _consumables.Add(food) != null
                : await _consumables.Update(food);
            if (!saved)
            {
                Error = "The food couldn't be saved.";
                return;
            }

            await _navigation.PopAsync();
            if (_onSaved != null) await _onSaved(food);
        }

        private Food? Validate()
        {
            if (string.IsNullOrWhiteSpace(Name)) return Fail("Give the food a name.");

            var calories = Parse.NonNegativeDecimal(Calories);
            if (calories == null) return Fail("Enter the calories per 100 g.");

            decimal? Optional(string text) => string.IsNullOrWhiteSpace(text) ? 0 : Parse.NonNegativeDecimal(text);
            var protein = Optional(Protein);
            var carbs = Optional(Carbs);
            var fat = Optional(Fat);
            var sugar = Optional(Sugar);
            var fiber = Optional(Fiber);
            var salt = Optional(Salt);
            if (protein == null || carbs == null || fat == null || sugar == null || fiber == null || salt == null)
                return Fail("Nutrition values must be numbers of 0 or more.");
            if (protein + carbs + fat + fiber > 100) return Fail("Macros add up to more than 100 g per 100 g.");

            Serving? serving = null;
            if (!string.IsNullOrWhiteSpace(ServingGrams))
            {
                if (Parse.PositiveDecimal(ServingGrams) is not { } grams) return Fail("The serving must weigh more than 0 g.");
                serving = new Serving(string.IsNullOrWhiteSpace(ServingLabel) ? "serving" : ServingLabel.Trim(), grams);
            }

            decimal? package = null;
            if (IsPackaged && !string.IsNullOrWhiteSpace(PackageGrams))
            {
                if (Parse.PositiveDecimal(PackageGrams) is not { } grams) return Fail("The package must weigh more than 0 g.");
                package = grams;
            }

            decimal? density = null;
            if (!string.IsNullOrWhiteSpace(CupGrams))
            {
                if (Parse.PositiveDecimal(CupGrams) is not { } grams || grams > 1000) return Fail("A cup should weigh between 1 and 1000 g.");
                // Keep the stored density when the rounded cup weight wasn't changed.
                density = _existing?.DensityGramsPerMl is { } kept && Math.Round(kept * CupMilliliters, 1) == grams
                    ? kept
                    : Math.Round(grams / CupMilliliters, 6);
            }

            var micronutrients = _existing?.NutritionPer100g.Micronutrients ?? MicronutrientAmounts.Empty;
            var nutrition = new Nutrition(calories.Value, protein.Value, carbs.Value, fat.Value, sugar.Value, salt.Value, fiber.Value, micronutrients);

            Error = null;
            return new Food(
                _existing?.Id ?? Guid.NewGuid(),
                Name,
                string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                _existing?.ImageUri ?? string.Empty,
                nutrition,
                Barcode,
                serving,
                (FoodKind)KindIndex)
            {
                PackageGrams = package,
                DensityGramsPerMl = density,
                Portions = _existing?.Portions.ToList() ?? new(),
                SourceId = _existing?.SourceId,
            };
        }

        private static decimal CupMilliliters => Measures.Volumes.Single(x => x.Name == "cup").Milliliters;

        private Food? Fail(string message)
        {
            Error = message;
            return null;
        }

        private async Task DeleteAsync()
        {
            if (_existing == null) return;
            if (!await _dialogs.ConfirmAsync("Delete food", $"Delete “{_existing.Name}”? Logged entries keep their nutrition.", "Delete")) return;

            if (!await _consumables.Delete(_existing.Id))
            {
                await _dialogs.AlertAsync("Can't delete", $"“{_existing.Name}” is an ingredient of a meal. Remove it from the meal first.");
                return;
            }
            await _navigation.PopAsync();
        }
    }
}
