using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Foods;
using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>Results from one online source: raw ingredients (USDA) or packaged foods (Open Food Facts).</summary>
    public sealed class OnlineSection : ViewModelBase
    {
        private string _status = string.Empty;

        public OnlineSection(FoodKind kind, string sourceName)
        {
            Kind = kind;
            SourceName = sourceName;
        }

        public FoodKind Kind { get; }
        public string SourceName { get; }
        public string Header => Kind == FoodKind.Raw ? $"Raw ingredients · {SourceName}" : $"Packaged foods · {SourceName}";

        public ObservableCollection<ConsumableItem> Results { get; } = new();
        public bool HasResults => Results.Count > 0;
        public string Status { get => _status; set { if (SetProperty(ref _status, value)) OnPropertyChanged(nameof(HasStatus)); } }
        public bool HasStatus => !string.IsNullOrEmpty(Status);

        internal Dictionary<Guid, Food> Foods { get; } = new();
        internal CancellationTokenSource? Search { get; set; }

        internal void Show(IReadOnlyList<Food> foods, string status)
        {
            Foods.Clear();
            foreach (var food in foods) Foods[food.Id] = food;
            Results.Replace(foods.Select((x, i) => ConsumableItemFactory.FromOnline(x, i < foods.Count - 1)));
            Status = status;
            OnPropertyChanged(nameof(HasResults));
        }
    }

    /// <summary>
    /// Search saved foods and meals, plus the online databases (raw ingredients and packaged foods). Either logs the
    /// chosen item (default) or hands it to a meal being built (<see cref="PickIngredient"/>); both ask how much first.
    /// </summary>
    public sealed class FoodSearchViewModel : ViewModelBase, IActivatable
    {
        private const int LocalDebounceMs = 250;
        private const int OnlineDebounceMs = 600;
        private const int MinimumOnlineQuery = 3;
        private const int MealsFilter = 2;
        /// <summary>At most this many built-in catalog foods per search, best matches first.</summary>
        public const int MaxCatalogResults = 40;

        private readonly IConsumableQueries _queries;
        private readonly IConsumableRepository _consumables;
        private readonly IFoodLookupService _lookup;
        private readonly FoodActions _foodActions;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;

        private string _query = string.Empty;
        private int _filterIndex;
        private CancellationTokenSource? _localDebounce;
        private Func<DraftIngredient, Task>? _pickIngredient;
        private Guid? _excludeId;

        public FoodSearchViewModel(
            IConsumableQueries queries,
            IConsumableRepository consumables,
            IFoodLookupService lookup,
            FoodActions foodActions,
            INavigationService navigation,
            TimeProvider clock)
        {
            _clock = clock;
            _queries = queries;
            _consumables = consumables;
            _lookup = lookup;
            _foodActions = foodActions;
            _navigation = navigation;

            BackCommand = new AsyncRelayCommand(_navigation.PopAsync);
            AddCommand = new AsyncRelayCommand(x => AddAsync((ConsumableItem)x!));
            AddOnlineCommand = new AsyncRelayCommand(x => AddOnlineAsync((ConsumableItem)x!));
            ScanCommand = new AsyncRelayCommand(ScanAsync);
            CreateFoodCommand = new AsyncRelayCommand(CreateFoodAsync);
            ArrangeSections();
        }

        private bool IsPicking => _pickIngredient != null;

        public string Title => IsPicking ? "Add ingredient" : "Add to today";
        public string DateText => IsPicking ? "Pick a food or meal, then say how much" : Format.LongDate(_clock.Today());

        public IList<string> Filters { get; } = new[] { "All", "My foods", "Meals" };

        public string Query
        {
            get => _query;
            set
            {
                if (!SetProperty(ref _query, value ?? string.Empty)) return;
                _ = SearchLocalDebouncedAsync();
                SearchOnline();
            }
        }

        public int FilterIndex
        {
            get => _filterIndex;
            set
            {
                if (!SetProperty(ref _filterIndex, value)) return;
                _ = SearchLocalAsync();
                SearchOnline();
            }
        }

        public ObservableCollection<ConsumableItem> Results { get; } = new();
        public bool HasResults => Results.Count > 0;
        public string EmptyText => string.IsNullOrWhiteSpace(Query)
            ? "No foods or meals saved yet."
            : $"Nothing on this device matches “{Query.Trim()}”.";

        /// <summary>One section per online source; raw ingredients first while building a meal, packaged foods first otherwise.</summary>
        public ObservableCollection<OnlineSection> OnlineSections { get; } = new();

        public ICommand BackCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand AddOnlineCommand { get; }
        public ICommand ScanCommand { get; }
        public ICommand CreateFoodCommand { get; }

        public OnlineSection? Section(FoodKind kind) => OnlineSections.FirstOrDefault(x => x.Kind == kind);

        private string Hint(OnlineSection section) => $"Type at least {MinimumOnlineQuery} letters to search {section.SourceName}.";

        private void ArrangeSections()
        {
            var order = IsPicking ? new[] { FoodKind.Raw, FoodKind.Packaged } : new[] { FoodKind.Packaged, FoodKind.Raw };
            OnlineSections.Replace(order
                .Select(kind => _lookup.SourceName(kind) is { } name ? new OnlineSection(kind, name) : null)
                .OfType<OnlineSection>());
            foreach (var section in OnlineSections) section.Status = Hint(section);
        }

        /// <summary>Switches to picking an ingredient: chosen items are passed on with their amount instead of being logged.</summary>
        public void PickIngredient(Func<DraftIngredient, Task> onPicked, Guid? excludeId = null)
        {
            _pickIngredient = onPicked;
            _excludeId = excludeId;
            ArrangeSections();
            OnPropertiesChanged(nameof(Title), nameof(DateText));
        }

        public Task ActivateAsync() => SearchLocalAsync();

        private async Task SearchLocalDebouncedAsync()
        {
            _localDebounce?.Cancel();
            var cts = _localDebounce = new CancellationTokenSource();
            try
            {
                await Task.Delay(LocalDebounceMs, cts.Token);
                await SearchLocalAsync();
            }
            catch (TaskCanceledException)
            {
            }
        }

        private async Task SearchLocalAsync()
        {
            var query = Query.Trim();
            // Without a query, only the user's own foods and meals; the built-in catalog shows up when searching.
            var results = await _queries.Search(query, StringComparisonType.Contains, includeCatalog: query.Length > 0);

            var filtered = FilterIndex switch
            {
                1 => results.Where(x => x.Kind == ConsumableKind.Food),
                MealsFilter => results.Where(x => x.Kind == ConsumableKind.Meal),
                _ => results
            };
            var mine = filtered
                .Where(x => x.Id != _excludeId && !x.IsCatalog)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase);
            // Catalog names read "Spices, basil, dried": names starting with the query first, then the shortest.
            var catalog = filtered
                .Where(x => x.IsCatalog)
                .OrderBy(x => x.Name.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
                .ThenBy(x => x.Name.Length)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Take(MaxCatalogResults);
            var list = mine.Concat(catalog).ToList();

            var items = new List<ConsumableItem>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                var showDivider = i < list.Count - 1;
                // Summaries carry no nutrition for meals; load those to show their totals.
                items.Add(list[i].Kind == ConsumableKind.Meal && await _consumables.Get(list[i].Id) is Meal meal
                    ? ConsumableItemFactory.FromMeal(meal, showDivider)
                    : ConsumableItemFactory.FromSummary(list[i], showDivider));
            }
            Results.Replace(items);
            OnPropertiesChanged(nameof(HasResults), nameof(EmptyText));
        }

        private void SearchOnline()
        {
            foreach (var section in OnlineSections) _ = SearchOnlineAsync(section);
        }

        private async Task SearchOnlineAsync(OnlineSection section)
        {
            section.Search?.Cancel();
            var query = Query.Trim();

            if (query.Length < MinimumOnlineQuery || FilterIndex == MealsFilter)
            {
                section.Show(Array.Empty<Food>(), FilterIndex == MealsFilter ? "Meals are only on this device." : Hint(section));
                return;
            }

            var cts = section.Search = new CancellationTokenSource();
            try
            {
                await Task.Delay(OnlineDebounceMs, cts.Token);
                section.Status = "Searching…";
                var foods = await _lookup.SearchOnlineAsync(query, section.Kind, cts.Token);
                if (cts.IsCancellationRequested) return;
                section.Show(foods, foods.Count == 0 ? $"No matches in {section.SourceName}." : string.Empty);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
            }
            catch (FoodSourceRefusedException ex)
            {
                section.Show(Array.Empty<Food>(), ex.LimitReached
                    ? $"{section.SourceName} has had too many searches for now. Add your own free API key under Profile › Food sources."
                    : $"{section.SourceName} refused the API key. Check it under Profile › Food sources.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Online search failed: {ex}");
                section.Show(Array.Empty<Food>(), $"Couldn't reach {section.SourceName}.");
            }
        }

        private async Task AddAsync(ConsumableItem item)
        {
            var consumable = await _consumables.Get(item.Id);
            if (consumable != null) await CompleteAsync(consumable);
        }

        private async Task AddOnlineAsync(ConsumableItem item)
        {
            if (OnlineSections.Select(x => x.Foods.GetValueOrDefault(item.Id)).OfType<Food>().FirstOrDefault() is not { } food) return;

            // Keep it on the device so it can be found again offline.
            Food saved;
            try
            {
                saved = await _lookup.ImportAsync(food);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or FoodSourceRefusedException)
            {
                Debug.WriteLine($"Import failed: {ex}");
                Section(food.Kind)?.Show(Array.Empty<Food>(), $"“{food.Name}” couldn't be saved. Try again.");
                return;
            }
            await CompleteAsync(saved);
        }

        /// <summary>Asks how much, then logs the item or passes it to the meal, and closes the search.</summary>
        private Task CompleteAsync(Consumable consumable)
        {
            if (_pickIngredient is not { } pick)
                return _foodActions.LogAsync(consumable, _navigation.PopAsync);

            return _foodActions.ChooseIngredientAmountAsync(consumable, async ingredient =>
            {
                await pick(ingredient);
                await _navigation.PopAsync();
            });
        }

        private Task ScanAsync()
        {
            if (_pickIngredient is { } pick)
                return _foodActions.ScanIngredientAsync(async ingredient =>
                {
                    await pick(ingredient);
                    await _navigation.PopAsync();
                });

            return _foodActions.ScanAndLogAsync(_navigation.PopAsync);
        }

        private Task CreateFoodAsync() =>
            _navigation.PushAsync<FoodEditorViewModel>(vm => vm.StartNew(onSaved: CompleteAsync));
    }
}
