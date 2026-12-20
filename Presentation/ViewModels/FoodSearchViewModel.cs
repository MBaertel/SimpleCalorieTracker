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
    /// <summary>How search results are grouped: by what the item is, not where it comes from.</summary>
    public enum SearchGroup
    {
        /// <summary>Raw and basic ingredients: the user's own, the built-in USDA catalog, and USDA online.</summary>
        Ingredients,
        /// <summary>Packaged products: the user's own (scanned or created) and Open Food Facts online.</summary>
        Packaged,
        /// <summary>The user's meals; only on this device.</summary>
        Meals
    }

    /// <summary>
    /// One group of search results: what is on the device first, then online results that aren't saved yet
    /// (an online result already on the device is shown once, as the saved one).
    /// </summary>
    public sealed class SearchSection : ViewModelBase
    {
        private IReadOnlyList<ConsumableItem> _local = Array.Empty<ConsumableItem>();
        private IReadOnlySet<string> _localKeys = new HashSet<string>();
        private IReadOnlyList<Food> _online = Array.Empty<Food>();
        private string _emptyText = string.Empty;
        private string _onlineNote = string.Empty;
        private bool _isVisible = true;

        public SearchSection(SearchGroup group, string? sourceName)
        {
            Group = group;
            SourceName = sourceName;
        }

        public SearchGroup Group { get; }

        /// <summary>The online source searched for this group, or null (meals, or no source configured).</summary>
        public string? SourceName { get; }

        public FoodKind? Kind => Group switch
        {
            SearchGroup.Ingredients => FoodKind.Raw,
            SearchGroup.Packaged => FoodKind.Packaged,
            _ => null
        };

        public string Header => Group switch
        {
            SearchGroup.Ingredients => "Ingredients",
            SearchGroup.Packaged => "Pre-packaged",
            _ => "Meals"
        };

        public ObservableCollection<ConsumableItem> Items { get; } = new();
        public bool HasItems => Items.Count > 0;

        /// <summary>Shown under the items: why the list is empty, and/or how the online search went.</summary>
        public string Status => Items.Count == 0 && _emptyText.Length > 0
            ? string.Join(" ", new[] { _emptyText, _onlineNote }.Where(x => x.Length > 0))
            : _onlineNote;
        public bool HasStatus => Status.Length > 0;

        /// <summary>False when the filter hides this group.</summary>
        public bool IsVisible { get => _isVisible; internal set => SetProperty(ref _isVisible, value); }

        internal Dictionary<Guid, Food> OnlineFoods { get; } = new();
        internal CancellationTokenSource? Search { get; set; }

        /// <param name="keys">Source ids and barcodes of every matching saved food, to hide online duplicates.</param>
        internal void SetLocal(IReadOnlyList<ConsumableItem> items, IReadOnlySet<string> keys, string emptyText)
        {
            _local = items;
            _localKeys = keys;
            _emptyText = emptyText;
            Rebuild();
        }

        internal void SetOnline(IReadOnlyList<Food> foods, string note)
        {
            _online = foods;
            _onlineNote = note;
            Rebuild();
        }

        private void Rebuild()
        {
            OnlineFoods.Clear();
            var online = _online
                .Where(x => !(x.SourceId != null && _localKeys.Contains(x.SourceId)) && !(x.Barcode != null && _localKeys.Contains(x.Barcode)))
                .ToList();
            foreach (var food in online) OnlineFoods[food.Id] = food;

            var all = _local.Concat(online.Select(x => ConsumableItemFactory.FromOnline(x, true, SourceName))).ToList();
            Items.Replace(all.Select((x, i) => x with { ShowDivider = i < all.Count - 1 }));
            OnPropertiesChanged(nameof(HasItems), nameof(Status), nameof(HasStatus));
        }
    }

    /// <summary>
    /// Search saved foods and meals plus the online databases, grouped into ingredients, pre-packaged foods and meals.
    /// Either logs the chosen item (default) or hands it to a meal being built (<see cref="PickIngredient"/>, which
    /// lists ingredients first); both ask how much first.
    /// </summary>
    public sealed class FoodSearchViewModel : ViewModelBase, IActivatable
    {
        private const int LocalDebounceMs = 250;
        private const int OnlineDebounceMs = 600;
        private const int MinimumOnlineQuery = 3;
        /// <summary>At most this many built-in catalog foods per search, best matches first.</summary>
        public const int MaxCatalogResults = 40;

        /// <summary>Filter chips: everything, or one group.</summary>
        private static readonly SearchGroup?[] FilterGroups = { null, SearchGroup.Ingredients, SearchGroup.Packaged, SearchGroup.Meals };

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
            ScanCommand = new AsyncRelayCommand(ScanAsync);
            CreateFoodCommand = new AsyncRelayCommand(CreateFoodAsync);
            ArrangeSections();
        }

        private bool IsPicking => _pickIngredient != null;

        public string Title => IsPicking ? "Add ingredient" : "Add to today";
        public string DateText => IsPicking ? "Pick an ingredient, food or meal, then say how much" : Format.LongDate(_clock.Today());

        public IList<string> Filters { get; } = new[] { "All", "Ingredients", "Pre-packaged", "Meals" };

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
                ApplyFilter();
                SearchOnline();
            }
        }

        /// <summary>Ingredients first while building a meal; meals, then pre-packaged foods, then ingredients otherwise.</summary>
        public ObservableCollection<SearchSection> Sections { get; } = new();

        public ICommand BackCommand { get; }
        /// <summary>Adds a saved item or an online result (which is saved on the device first).</summary>
        public ICommand AddCommand { get; }
        public ICommand ScanCommand { get; }
        public ICommand CreateFoodCommand { get; }

        public SearchSection Section(SearchGroup group) => Sections.First(x => x.Group == group);

        private string Hint(SearchSection section) => $"Type at least {MinimumOnlineQuery} letters to search {section.SourceName}.";

        private void ArrangeSections()
        {
            var order = IsPicking
                ? new[] { SearchGroup.Ingredients, SearchGroup.Packaged, SearchGroup.Meals }
                : new[] { SearchGroup.Meals, SearchGroup.Packaged, SearchGroup.Ingredients };
            Sections.Replace(order.Select(group => new SearchSection(group, group switch
            {
                SearchGroup.Ingredients => _lookup.SourceName(FoodKind.Raw),
                SearchGroup.Packaged => _lookup.SourceName(FoodKind.Packaged),
                _ => null
            })));
            ApplyFilter();
            foreach (var section in Sections.Where(x => x.SourceName != null))
                section.SetOnline(Array.Empty<Food>(), Hint(section));
        }

        private void ApplyFilter()
        {
            var only = FilterGroups.ElementAtOrDefault(FilterIndex);
            foreach (var section in Sections) section.IsVisible = only == null || section.Group == only;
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
            var results = (await _queries.Search(query, StringComparisonType.Contains, includeCatalog: query.Length > 0))
                .Where(x => x.Id != _excludeId)
                .ToList();
            var keys = results.SelectMany(x => new[] { x.SourceId, x.Barcode }).OfType<string>().ToHashSet();

            static IEnumerable<ConsumableSummary> ByName(IEnumerable<ConsumableSummary> items) =>
                items.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase);

            var foods = results.Where(x => x.Kind == ConsumableKind.Food).ToList();
            // Catalog names read "Spices, basil, dried": names starting with the query first, then the shortest.
            var catalog = foods
                .Where(x => x.IsCatalog)
                .OrderBy(x => x.Name.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
                .ThenBy(x => x.Name.Length)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Take(MaxCatalogResults);
            var ingredients = ByName(foods.Where(x => !x.IsCatalog && x.FoodKind == FoodKind.Raw)).Concat(catalog);
            var packaged = ByName(foods.Where(x => !x.IsCatalog && x.FoodKind == FoodKind.Packaged));

            var meals = new List<ConsumableItem>();
            foreach (var summary in ByName(results.Where(x => x.Kind == ConsumableKind.Meal)))
            {
                // Summaries carry no nutrition for meals; load those to show their totals.
                meals.Add(await _consumables.Get(summary.Id) is Meal meal
                    ? ConsumableItemFactory.FromMeal(meal, true)
                    : ConsumableItemFactory.FromSummary(summary, true));
            }

            string Empty(string what) => query.Length == 0 ? $"No {what} saved yet." : $"No {what} match “{query}”.";
            Section(SearchGroup.Ingredients).SetLocal(ingredients.Select(x => ConsumableItemFactory.FromSummary(x, true)).ToList(), keys, Empty("ingredients"));
            Section(SearchGroup.Packaged).SetLocal(packaged.Select(x => ConsumableItemFactory.FromSummary(x, true)).ToList(), keys, Empty("pre-packaged foods"));
            Section(SearchGroup.Meals).SetLocal(meals, keys, Empty("meals"));
        }

        private void SearchOnline()
        {
            foreach (var section in Sections.Where(x => x.SourceName != null)) _ = SearchOnlineAsync(section);
        }

        /// <summary>
        /// Results seen before (kept on the device) come first, as soon as the typing pauses; then the online source is
        /// searched and its new results are added after them. If it can't be reached, the kept ones stay.
        /// </summary>
        private async Task SearchOnlineAsync(SearchSection section)
        {
            section.Search?.Cancel();
            var query = Query.Trim();

            if (!section.IsVisible)
            {
                section.SetOnline(Array.Empty<Food>(), string.Empty);
                return;
            }
            if (query.Length == 0)
            {
                section.SetOnline(Array.Empty<Food>(), Hint(section));
                return;
            }

            var cts = section.Search = new CancellationTokenSource();
            IReadOnlyList<Food> recent = Array.Empty<Food>();
            try
            {
                await Task.Delay(LocalDebounceMs, cts.Token);
                recent = await _lookup.SearchRecentAsync(query, section.Kind!.Value, cts.Token);
                if (cts.IsCancellationRequested) return;
                if (query.Length < MinimumOnlineQuery)
                {
                    section.SetOnline(recent, Hint(section));
                    return;
                }

                section.SetOnline(recent, $"Searching {section.SourceName}…");
                await Task.Delay(OnlineDebounceMs - LocalDebounceMs, cts.Token);
                var foods = await _lookup.SearchOnlineAsync(query, section.Kind!.Value, cts.Token);
                if (cts.IsCancellationRequested) return;
                var merged = Merge(recent, foods);
                section.SetOnline(merged, merged.Count == 0 ? $"No matches in {section.SourceName}." : string.Empty);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
            }
            catch (FoodSourceRefusedException ex)
            {
                section.SetOnline(recent, ex.LimitReached
                    ? $"{section.SourceName} has had too many searches for now. Add your own free API key under Profile › Food sources."
                    : $"{section.SourceName} refused the API key. Check it under Profile › Food sources.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Online search failed: {ex}");
                section.SetOnline(recent, $"Couldn't reach {section.SourceName}.");
            }
        }

        /// <summary>Kept results first (with the fresh online data where there is some), then the online ones not kept yet.</summary>
        private static IReadOnlyList<Food> Merge(IReadOnlyList<Food> recent, IReadOnlyList<Food> online)
        {
            static string? Key(Food x) => x.Barcode ?? x.SourceId;
            var fresh = online.Where(x => Key(x) != null).DistinctBy(Key).ToDictionary(x => Key(x)!);
            var kept = recent.Select(x => Key(x) is { } key && fresh.TryGetValue(key, out var newer) ? newer : x).ToList();
            var keptKeys = kept.Select(Key).OfType<string>().ToHashSet();
            return kept.Concat(online.Where(x => Key(x) is not { } key || !keptKeys.Contains(key))).ToList();
        }

        private async Task AddAsync(ConsumableItem item)
        {
            if (Sections.Select(x => x.OnlineFoods.GetValueOrDefault(item.Id)).OfType<Food>().FirstOrDefault() is { } online)
            {
                await AddOnlineAsync(online);
                return;
            }
            var consumable = await _consumables.Get(item.Id);
            if (consumable != null) await CompleteAsync(consumable);
        }

        private async Task AddOnlineAsync(Food food)
        {
            // Saved first: importing fills in what the search left out (e.g. cup and spoon sizes) for the amount popup.
            Food saved;
            try
            {
                saved = await _lookup.ImportAsync(food);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or FoodSourceRefusedException)
            {
                Debug.WriteLine($"Import failed: {ex}");
                var section = Sections.First(x => x.OnlineFoods.ContainsKey(food.Id));
                section.SetOnline(Array.Empty<Food>(), $"“{food.Name}” couldn't be saved. Try again.");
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
