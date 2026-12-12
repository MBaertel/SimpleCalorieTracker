using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed record IngredientRow(int Index, string Name, string Detail, bool ShowDivider);

    /// <summary>
    /// Builds a meal from ingredients. A new meal is kept in the shared <see cref="MealDraft"/> ("Cooking now"),
    /// so it survives leaving the page; an existing meal is edited in a local copy until saved.
    /// Ingredients can be given in any unit the food has (cups, tablespoons, part of a package…); the weight is what counts.
    /// Like a food, a meal is measured in grams: weigh the finished meal for accurate nutrition per 100 g.
    /// </summary>
    public sealed class MealEditorViewModel : ViewModelBase, IActivatable
    {
        private readonly IConsumableRepository _consumables;
        private readonly MealDraft _draft;
        private readonly FoodActions _foodActions;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;

        private Meal? _existing;
        private readonly List<DraftIngredient> _local = new();
        private string _name = string.Empty, _cookedWeight = string.Empty, _portions = string.Empty;
        private string? _error;

        public MealEditorViewModel(IConsumableRepository consumables, MealDraft draft, FoodActions foodActions,
            IDialogService dialogs, INavigationService navigation)
        {
            _consumables = consumables;
            _draft = draft;
            _foodActions = foodActions;
            _dialogs = dialogs;
            _navigation = navigation;

            AddIngredientCommand = new AsyncRelayCommand(AddIngredientAsync);
            ScanIngredientCommand = new AsyncRelayCommand(ScanIngredientAsync);
            EditIngredientCommand = new AsyncRelayCommand(x => EditIngredientAsync((IngredientRow)x!));
            RemoveIngredientCommand = new RelayCommand(x => RemoveIngredient((IngredientRow)x!));
            SaveCommand = new AsyncRelayCommand(SaveAsync);
            DiscardCommand = new AsyncRelayCommand(DiscardAsync);
        }

        private bool IsNew => _existing == null;
        private IReadOnlyList<DraftIngredient> Current => IsNew ? _draft.Ingredients : _local;

        public string Title => IsNew ? "New meal" : "Edit meal";
        public string DiscardText => IsNew ? "Discard meal" : "Delete meal";

        public string Name { get => _name; set { if (SetProperty(ref _name, value)) Persist(); } }

        /// <summary>Weight of the finished meal in grams; empty = the sum of the ingredients.</summary>
        public string CookedWeight { get => _cookedWeight; set { if (SetProperty(ref _cookedWeight, value)) { Persist(); RefreshTotals(); } } }

        public string Portions { get => _portions; set { if (SetProperty(ref _portions, value)) { Persist(); RefreshTotals(); } } }

        public ObservableCollection<IngredientRow> Ingredients { get; } = new();
        public bool HasIngredients => Ingredients.Count > 0;

        public string RawWeightPlaceholder => $"{Format.Number(Current.Sum(x => x.Grams))} (sum of ingredients)";
        public string IngredientsHeader => $"Ingredients · {Current.Count}";
        public string TotalsText { get; private set; } = string.Empty;
        public string PreviewText { get; private set; } = string.Empty;

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand AddIngredientCommand { get; }
        public ICommand ScanIngredientCommand { get; }
        public ICommand EditIngredientCommand { get; }
        public ICommand RemoveIngredientCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DiscardCommand { get; }

        public void StartNew()
        {
            _existing = null;
            _local.Clear();
            LoadFields(_draft.Name, _draft.CookedWeight, _draft.Portions);
        }

        public void Edit(Meal meal)
        {
            _existing = meal;
            _local.Clear();
            _local.AddRange(meal.Ingredients.Select(x => new DraftIngredient(x.Consumable, x.Grams, x.Amount)));
            LoadFields(meal.Name, Format.Input(meal.CookedWeightGrams), Format.Input(meal.Portions));
        }

        public Task ActivateAsync()
        {
            // The draft may have changed elsewhere (e.g. "Scan ingredient" on the Food tab).
            if (IsNew) LoadFields(_draft.Name, _draft.CookedWeight, _draft.Portions);
            return Task.CompletedTask;
        }

        private void LoadFields(string name, string cookedWeight, string portions)
        {
            _name = name;
            _cookedWeight = cookedWeight;
            _portions = portions;
            Error = null;
            OnPropertiesChanged(nameof(Name), nameof(CookedWeight), nameof(Portions), nameof(Title), nameof(DiscardText));
            RefreshIngredients();
        }

        private void Persist()
        {
            if (IsNew) _draft.Update(Name, CookedWeight, Portions);
        }

        private void RefreshIngredients()
        {
            var current = Current;
            Ingredients.Replace(current.Select((x, i) => new IngredientRow(
                i,
                x.Consumable.Name,
                Detail(x),
                i < current.Count - 1)));
            OnPropertiesChanged(nameof(HasIngredients), nameof(IngredientsHeader), nameof(RawWeightPlaceholder));
            RefreshTotals();
        }

        /// <summary>"1½ cups · 121 g · 459 kcal", or "150 g · 230 kcal".</summary>
        private static string Detail(DraftIngredient x)
        {
            var kcal = $"{Format.Number(x.Consumable.GetNutrition(x.Grams).Calories)} kcal";
            var kind = x.Consumable is Food { Kind: FoodKind.Raw } ? " · raw" : string.Empty;
            return x.Amount == null
                ? $"{Format.Smart(x.Grams)} g · {kcal}{kind}"
                : $"{x.AmountText} · {Format.Smart(x.Grams)} g · {kcal}{kind}";
        }

        private void RefreshTotals()
        {
            var meal = BuildMeal(out _);
            if (meal == null || meal.Ingredients.Count == 0)
            {
                TotalsText = "Add the ingredients as you cook.";
                PreviewText = string.Empty;
            }
            else
            {
                var total = meal.TotalNutrition;
                TotalsText = $"{Format.Number(total.Calories)} kcal · {Format.Number(total.Protein)} g protein · " +
                             $"{Format.Number(total.Carbs)} g carbs · {Format.Number(total.Fat)} g fat";
                var per100 = $"{Format.Number(meal.NutritionPer100g.Calories)} kcal/100 g from {Format.Number(meal.TotalWeightGrams)} g";
                PreviewText = meal.PortionGrams is { } portion
                    ? $"{per100} · {meal.Portions} portions of {Format.Number(portion)} g ({Format.Number(meal.GetNutrition(portion).Calories)} kcal)"
                    : per100;
            }
            OnPropertiesChanged(nameof(TotalsText), nameof(PreviewText));
        }

        private async Task AddIngredientAsync()
        {
            await _navigation.PushAsync<FoodSearchViewModel>(vm =>
                vm.PickIngredient(ingredient =>
                {
                    AddIngredient(ingredient);
                    return Task.CompletedTask;
                }, excludeId: _existing?.Id));
        }

        private Task ScanIngredientAsync() =>
            _foodActions.ScanIngredientAsync(ingredient =>
            {
                AddIngredient(ingredient);
                return Task.CompletedTask;
            });

        private void AddIngredient(DraftIngredient ingredient)
        {
            if (IsNew) _draft.Add(ingredient);
            else _local.Add(ingredient);
            RefreshIngredients();
        }

        private Task EditIngredientAsync(IngredientRow row)
        {
            var index = row.Index;
            var current = Current[index];
            return _foodActions.ChooseIngredientAmountAsync(current.Consumable, updated =>
            {
                if (IsNew) _draft.Replace(index, updated);
                else _local[index] = updated;
                RefreshIngredients();
                return Task.CompletedTask;
            }, current);
        }

        private void RemoveIngredient(IngredientRow row)
        {
            if (IsNew) _draft.RemoveAt(row.Index);
            else _local.RemoveAt(row.Index);
            RefreshIngredients();
        }

        /// <summary>The meal as entered, or null with <paramref name="error"/> when a field is invalid.</summary>
        private Meal? BuildMeal(out string? error)
        {
            error = null;
            decimal? cookedWeight = null;
            int? portions = null;

            if (!string.IsNullOrWhiteSpace(CookedWeight))
            {
                cookedWeight = Parse.PositiveDecimal(CookedWeight);
                if (cookedWeight == null) { error = "The cooked weight must be more than 0 g."; return null; }
            }
            if (!string.IsNullOrWhiteSpace(Portions))
            {
                portions = Parse.PositiveInt(Portions);
                if (portions == null) { error = "Portions must be a whole number of 1 or more."; return null; }
            }

            var name = string.IsNullOrWhiteSpace(Name) ? "Meal" : Name;
            return new Meal(_existing?.Id ?? Guid.NewGuid(), name, _existing?.Description, _existing?.ImageUri ?? string.Empty,
                Current.Select(x => x.ToIngredient()), cookedWeight, portions);
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "Give the meal a name."; return; }
            if (Current.Count == 0) { Error = "Add at least one ingredient."; return; }

            var meal = BuildMeal(out var error);
            if (meal == null) { Error = error; return; }

            var saved = IsNew ? await _consumables.Add(meal) != null : await _consumables.Update(meal);
            if (!saved) { Error = "The meal couldn't be saved."; return; }

            if (IsNew) _draft.Clear();
            await _navigation.PopAsync();
        }

        private async Task DiscardAsync()
        {
            if (IsNew)
            {
                if (_draft.IsStarted && !await _dialogs.ConfirmAsync("Discard meal", "Throw away this meal and its ingredients?", "Discard"))
                    return;
                _draft.Clear();
                await _navigation.PopAsync();
                return;
            }

            if (!await _dialogs.ConfirmAsync("Delete meal", $"Delete “{_existing!.Name}”? Logged entries keep their nutrition.", "Delete"))
                return;
            if (!await _consumables.Delete(_existing.Id))
            {
                await _dialogs.AlertAsync("Can't delete", $"“{_existing.Name}” is an ingredient of another meal.");
                return;
            }
            await _navigation.PopAsync();
        }
    }
}
