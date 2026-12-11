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
    /// <summary>
    /// Search saved foods and meals, plus the online database. Either logs the chosen item (default)
    /// or hands it to a meal being built (<see cref="PickIngredient"/>).
    /// </summary>
    public sealed class FoodSearchViewModel : ViewModelBase, IActivatable
    {
        private const int LocalDebounceMs = 250;
        private const int OnlineDebounceMs = 600;
        private const int MinimumOnlineQuery = 3;
        private const int MealsFilter = 2;

        private readonly IConsumableQueries _queries;
        private readonly IConsumableRepository _consumables;
        private readonly IFoodLookupService _lookup;
        private readonly FoodActions _foodActions;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;
        private readonly Dictionary<Guid, Food> _onlineFoods = new();

        private string _query = string.Empty;
        private int _filterIndex;
        private CancellationTokenSource? _localDebounce;
        private CancellationTokenSource? _onlineSearch;
        private Func<Consumable, decimal, Task>? _pickIngredient;
        private Guid? _excludeId;
        private string _onlineStatus = string.Empty;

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
            OnlineStatus = OnlineHint;
        }

        private bool IsPicking => _pickIngredient != null;

        public string Title => IsPicking ? "Add ingredient" : "Add to today";
        public string DateText => IsPicking ? "Pick a food or meal, then enter its weight" : Format.LongDate(_clock.Today());
        public string OnlineHeader => _lookup.OnlineSourceName;

        public IList<string> Filters { get; } = new[] { "All", "My foods", "Meals" };

        public string Query
        {
            get => _query;
            set
            {
                if (!SetProperty(ref _query, value ?? string.Empty)) return;
                _ = SearchLocalDebouncedAsync();
                _ = SearchOnlineAsync();
            }
        }

        public int FilterIndex
        {
            get => _filterIndex;
            set
            {
                if (!SetProperty(ref _filterIndex, value)) return;
                _ = SearchLocalAsync();
                _ = SearchOnlineAsync();
            }
        }

        public ObservableCollection<ConsumableItem> Results { get; } = new();
        public bool HasResults => Results.Count > 0;
        public string EmptyText => string.IsNullOrWhiteSpace(Query)
            ? "No foods or meals saved yet."
            : $"Nothing on this device matches “{Query.Trim()}”.";

        public ObservableCollection<ConsumableItem> OnlineResults { get; } = new();
        public bool HasOnlineResults => OnlineResults.Count > 0;
        public string OnlineStatus { get => _onlineStatus; private set { if (SetProperty(ref _onlineStatus, value)) OnPropertyChanged(nameof(HasOnlineStatus)); } }
        public bool HasOnlineStatus => !string.IsNullOrEmpty(OnlineStatus);

        public ICommand BackCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand AddOnlineCommand { get; }
        public ICommand ScanCommand { get; }
        public ICommand CreateFoodCommand { get; }

        private string OnlineHint => $"Type at least {MinimumOnlineQuery} letters to search {_lookup.OnlineSourceName}.";

        /// <summary>Switches to picking an ingredient: chosen items are passed on with their weight instead of being logged.</summary>
        public void PickIngredient(Func<Consumable, decimal, Task> onPicked, Guid? excludeId = null)
        {
            _pickIngredient = onPicked;
            _excludeId = excludeId;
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
            var results = await _queries.Search(Query.Trim(), StringComparisonType.Contains);

            var filtered = FilterIndex switch
            {
                1 => results.Where(x => x.Kind == ConsumableKind.Food),
                MealsFilter => results.Where(x => x.Kind == ConsumableKind.Meal),
                _ => results
            };
            var list = filtered
                .Where(x => x.Id != _excludeId)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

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

        private async Task SearchOnlineAsync()
        {
            _onlineSearch?.Cancel();
            var query = Query.Trim();

            if (query.Length < MinimumOnlineQuery || FilterIndex == MealsFilter)
            {
                ShowOnline(Array.Empty<Food>(), FilterIndex == MealsFilter ? "Meals are only on this device." : OnlineHint);
                return;
            }

            var cts = _onlineSearch = new CancellationTokenSource();
            try
            {
                await Task.Delay(OnlineDebounceMs, cts.Token);
                OnlineStatus = "Searching…";
                var foods = await _lookup.SearchOnlineAsync(query, cts.Token);
                if (cts.IsCancellationRequested) return;
                ShowOnline(foods, foods.Count == 0 ? $"No matches in {_lookup.OnlineSourceName}." : string.Empty);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Online search failed: {ex}");
                ShowOnline(Array.Empty<Food>(), $"Couldn't reach {_lookup.OnlineSourceName}.");
            }
        }

        private void ShowOnline(IReadOnlyList<Food> foods, string status)
        {
            _onlineFoods.Clear();
            foreach (var food in foods) _onlineFoods[food.Id] = food;
            OnlineResults.Replace(foods.Select((x, i) => ConsumableItemFactory.FromOnline(x, _lookup.OnlineSourceName, i < foods.Count - 1)));
            OnlineStatus = status;
            OnPropertyChanged(nameof(HasOnlineResults));
        }

        private async Task AddAsync(ConsumableItem item)
        {
            var consumable = await _consumables.Get(item.Id);
            if (consumable != null && await CompleteAsync(consumable))
                await _navigation.PopAsync();
        }

        private async Task AddOnlineAsync(ConsumableItem item)
        {
            if (!_onlineFoods.TryGetValue(item.Id, out var food)) return;

            // Keep it on the device so it can be found again offline.
            var saved = await _lookup.ImportAsync(food);
            if (await CompleteAsync(saved))
                await _navigation.PopAsync();
        }

        /// <summary>Logs the item or passes it to the meal. True when done.</summary>
        private async Task<bool> CompleteAsync(Consumable consumable)
        {
            if (_pickIngredient == null)
                return await _foodActions.LogAsync(consumable);

            var grams = await _foodActions.PromptGramsAsync(consumable, "Add to meal");
            if (grams == null) return false;
            await _pickIngredient(consumable, grams.Value);
            return true;
        }

        private async Task ScanAsync()
        {
            if (_pickIngredient != null)
            {
                if (await _foodActions.ScanIngredientAsync() is { } ingredient)
                {
                    await _pickIngredient(ingredient.Consumable, ingredient.Grams);
                    await _navigation.PopAsync();
                }
                return;
            }

            if (await _foodActions.ScanAndLogAsync())
                await _navigation.PopAsync();
        }

        private Task CreateFoodAsync() =>
            _navigation.PushAsync<FoodEditorViewModel>(vm => vm.StartNew(onSaved: async food =>
            {
                if (await CompleteAsync(food))
                    await _navigation.PopAsync();
            }));
    }
}
