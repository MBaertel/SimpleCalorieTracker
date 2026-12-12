using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Persistence.Consumables;
using ApplicationLibrary.Persistence.Supplements;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using ApplicationServices.Utils;
using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>A supplement with its dose, and how many doses were taken today.</summary>
    public sealed record SupplementItem(Guid Id, string Name, string Detail, string TakenText, bool IsTaken, bool ShowDivider);

    public sealed class FoodViewModel : ViewModelBase, IActivatable
    {
        private const int MealsSegment = 0, FoodsSegment = 1, SupplementsSegment = 2;

        private readonly IConsumableQueries _queries;
        private readonly IConsumableRepository _consumables;
        private readonly ISupplementQueries _supplements;
        private readonly ITrackingQueries _trackingQueries;
        private readonly ITrackingService _tracking;
        private readonly MealDraft _draft;
        private readonly FoodActions _foodActions;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;
        private int _selectedSegment;

        public FoodViewModel(
            IConsumableQueries queries,
            IConsumableRepository consumables,
            ISupplementQueries supplements,
            ITrackingQueries trackingQueries,
            ITrackingService tracking,
            MealDraft draft,
            FoodActions foodActions,
            INavigationService navigation,
            IUiDispatcher dispatcher,
            TimeProvider clock)
        {
            _clock = clock;
            _queries = queries;
            _consumables = consumables;
            _supplements = supplements;
            _trackingQueries = trackingQueries;
            _tracking = tracking;
            _draft = draft;
            _foodActions = foodActions;
            _navigation = navigation;

            SearchCommand = new AsyncRelayCommand(() => _navigation.PushAsync<FoodSearchViewModel>());
            CreateMealCommand = new AsyncRelayCommand(OpenDraftAsync);
            ContinueMealCommand = new AsyncRelayCommand(OpenDraftAsync);
            ScanIngredientCommand = new AsyncRelayCommand(ScanIngredientAsync);
            OpenMealCommand = new AsyncRelayCommand(x => OpenMealAsync((ConsumableItem)x!));
            CreateFoodCommand = new AsyncRelayCommand(() => _navigation.PushAsync<FoodEditorViewModel>(vm => vm.StartNew()));
            ScanProductCommand = new AsyncRelayCommand(() => _foodActions.ScanIntoLibraryAsync(ActivateAsync));
            OpenFoodCommand = new AsyncRelayCommand(x => OpenFoodAsync((ConsumableItem)x!));
            AddSupplementCommand = new AsyncRelayCommand(() => _navigation.PushAsync<SupplementEditorViewModel>(vm => vm.StartNew()));
            OpenSupplementCommand = new AsyncRelayCommand(x => OpenSupplementAsync((SupplementItem)x!));
            LogSupplementCommand = new AsyncRelayCommand(x => LogSupplementAsync((SupplementItem)x!));

            _draft.Changed += (_, _) => dispatcher.Post(RefreshDraft);
        }

        public IList<string> Segments { get; } = new[] { "Meals", "My foods", "Supplements" };

        public int SelectedSegment
        {
            get => _selectedSegment;
            set
            {
                if (!SetProperty(ref _selectedSegment, value)) return;
                OnPropertiesChanged(nameof(IsMeals), nameof(IsFoods), nameof(IsSupplements));
            }
        }

        public bool IsMeals => SelectedSegment == MealsSegment;
        public bool IsFoods => SelectedSegment == FoodsSegment;
        public bool IsSupplements => SelectedSegment == SupplementsSegment;

        // "Cooking now": the meal being put together.
        public bool HasDraft => _draft.IsStarted;
        public string DraftTitle => string.IsNullOrWhiteSpace(_draft.Name) ? "New meal" : _draft.Name;
        public string DraftSubtitle =>
            $"{(_draft.Ingredients.Count == 1 ? "1 ingredient" : $"{_draft.Ingredients.Count} ingredients")} · {Format.Number(_draft.Calories)} kcal so far";

        public ObservableCollection<ConsumableItem> Meals { get; } = new();
        public ObservableCollection<ConsumableItem> Foods { get; } = new();
        public ObservableCollection<SupplementItem> Supplements { get; } = new();
        public bool HasMeals => Meals.Count > 0;
        public bool HasFoods => Foods.Count > 0;
        public bool HasSupplements => Supplements.Count > 0;
        public string MealsHeader => $"Your meals · {Meals.Count}";
        public string FoodsHeader => $"Your foods · {Foods.Count}";
        public string SupplementsHeader => $"Your supplements · {Supplements.Count}";

        public ICommand SearchCommand { get; }
        public ICommand CreateMealCommand { get; }
        public ICommand ContinueMealCommand { get; }
        public ICommand ScanIngredientCommand { get; }
        public ICommand OpenMealCommand { get; }
        public ICommand CreateFoodCommand { get; }
        public ICommand ScanProductCommand { get; }
        public ICommand OpenFoodCommand { get; }
        public ICommand AddSupplementCommand { get; }
        public ICommand OpenSupplementCommand { get; }
        public ICommand LogSupplementCommand { get; }

        public void ShowMeals() => SelectedSegment = MealsSegment;

        public async Task ActivateAsync()
        {
            // The built-in ingredient catalog is found by search, not listed here.
            var all = await _queries.Search(string.Empty, includeCatalog: false);
            var sorted = all.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

            var foods = sorted.Where(x => x.Kind == ConsumableKind.Food).ToList();
            Foods.Replace(foods.Select((x, i) => ConsumableItemFactory.FromSummary(x, i < foods.Count - 1)));

            // The list read model has no recipe details, so load each meal for its weight, portions and macro split.
            var mealSummaries = sorted.Where(x => x.Kind == ConsumableKind.Meal).ToList();
            var meals = new List<ConsumableItem>();
            for (var i = 0; i < mealSummaries.Count; i++)
            {
                var showDivider = i < mealSummaries.Count - 1;
                meals.Add(await _consumables.Get(mealSummaries[i].Id) is Meal meal
                    ? ConsumableItemFactory.FromMeal(meal, showDivider)
                    : ConsumableItemFactory.FromSummary(mealSummaries[i], showDivider));
            }
            Meals.Replace(meals);

            await LoadSupplementsAsync();
            RefreshDraft();
            OnPropertiesChanged(nameof(HasMeals), nameof(HasFoods), nameof(MealsHeader), nameof(FoodsHeader));
        }

        private async Task LoadSupplementsAsync()
        {
            var supplements = await _supplements.GetAll();
            var today = _clock.Today();
            var taken = (await _trackingQueries.GetEntries(today.StartOfDay(), today.EndOfDay()))
                .OfType<SupplementEntry>()
                .GroupBy(x => x.SupplementId)
                .ToDictionary(x => x.Key, x => x.Sum(e => e.Doses));

            Supplements.Replace(supplements.Select((x, i) =>
            {
                var doses = taken.GetValueOrDefault(x.Id);
                return new SupplementItem(
                    x.Id,
                    x.Name,
                    DoseDetail(x),
                    doses > 0 ? $"Taken today{(doses != 1 ? $" ×{Format.Smart(doses)}" : "")}" : string.Empty,
                    doses > 0,
                    i < supplements.Count - 1);
            }));
            OnPropertiesChanged(nameof(HasSupplements), nameof(SupplementsHeader));
        }

        /// <summary>"1 tablet · 20 µg vitamin D".</summary>
        private static string DoseDetail(Supplement supplement)
        {
            var contents = supplement.PerDose.Values
                .OrderBy(x => x.Key)
                .Take(2)
                .Select(x =>
                {
                    var info = Micronutrients.Get(x.Key);
                    return $"{Format.Smart(x.Value)} {info.UnitSymbol} {info.Name}";
                })
                .ToList();
            var more = supplement.PerDose.Values.Count - contents.Count;
            if (more > 0) contents.Add($"+{more} more");
            return string.Join(" · ", new[] { $"1 {supplement.DoseLabel}" }.Concat(contents));
        }

        private void RefreshDraft() =>
            OnPropertiesChanged(nameof(HasDraft), nameof(DraftTitle), nameof(DraftSubtitle));

        private Task OpenDraftAsync() =>
            _navigation.PushAsync<MealEditorViewModel>(vm => vm.StartNew());

        private Task ScanIngredientAsync() =>
            _foodActions.ScanIngredientAsync(ingredient =>
            {
                _draft.Add(ingredient);
                return Task.CompletedTask;
            });

        private async Task OpenMealAsync(ConsumableItem item)
        {
            if (await _consumables.Get(item.Id) is Meal meal)
                await _navigation.PushAsync<MealEditorViewModel>(vm => vm.Edit(meal));
        }

        private async Task OpenFoodAsync(ConsumableItem item)
        {
            if (await _consumables.Get(item.Id) is Food food)
                await _navigation.PushAsync<FoodEditorViewModel>(vm => vm.Edit(food));
        }

        private async Task OpenSupplementAsync(SupplementItem item)
        {
            var supplement = (await _supplements.GetAll()).FirstOrDefault(x => x.Id == item.Id);
            if (supplement != null)
                await _navigation.PushAsync<SupplementEditorViewModel>(vm => vm.Edit(supplement));
        }

        private async Task LogSupplementAsync(SupplementItem item)
        {
            var supplement = (await _supplements.GetAll()).FirstOrDefault(x => x.Id == item.Id);
            if (supplement == null) return;

            await _tracking.AddSupplementEntry(supplement);
            await LoadSupplementsAsync();
        }
    }
}
