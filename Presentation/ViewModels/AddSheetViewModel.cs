using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Persistence.Consumables;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using Domain.Foods;
using Domain.Tracking;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed class AddSheetViewModel : ViewModelBase, IActivatable
    {
        private const int RecentLookbackDays = 14;
        private const int MaxRecent = 5;

        private readonly MainViewModel _main;
        private readonly FoodActions _foodActions;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly ITrackingService _tracking;
        private readonly ITrackingQueries _trackingQueries;
        private readonly IConsumableRepository _consumables;
        private readonly TimeProvider _clock;

        public AddSheetViewModel(
            MainViewModel main,
            FoodActions foodActions,
            INavigationService navigation,
            IDialogService dialogs,
            ITrackingService tracking,
            ITrackingQueries trackingQueries,
            IConsumableRepository consumables,
            TimeProvider clock)
        {
            _clock = clock;
            _main = main;
            _foodActions = foodActions;
            _navigation = navigation;
            _dialogs = dialogs;
            _tracking = tracking;
            _trackingQueries = trackingQueries;
            _consumables = consumables;

            SearchFoodCommand = new AsyncRelayCommand(SearchFoodAsync);
            QuickKcalCommand = new AsyncRelayCommand(QuickKcalAsync);
            CustomMealCommand = new AsyncRelayCommand(CustomMealAsync);
            ScanBarcodeCommand = new AsyncRelayCommand(ScanBarcodeAsync);
            ExerciseCommand = new AsyncRelayCommand(ExerciseAsync);
            WeightCommand = new AsyncRelayCommand(WeightAsync);
            AddRecentCommand = new AsyncRelayCommand(x => AddRecentAsync((RecentItem)x!));
        }

        public ObservableCollection<RecentItem> Recent { get; } = new();
        public bool HasRecent => Recent.Count > 0;

        public ICommand SearchFoodCommand { get; }
        public ICommand QuickKcalCommand { get; }
        public ICommand CustomMealCommand { get; }
        public ICommand ScanBarcodeCommand { get; }
        public ICommand ExerciseCommand { get; }
        public ICommand WeightCommand { get; }
        public ICommand AddRecentCommand { get; }

        private decimal? _lastWeightKg;

        public async Task ActivateAsync()
        {
            var now = _clock.Now();
            var entries = await _trackingQueries.GetEntries(now.AddDays(-RecentLookbackDays), now);
            _lastWeightKg = entries.OfType<WeightEntry>().LastOrDefault()?.WeightKg;

            var latestPerConsumable = entries
                .OfType<IntakeEntry>()
                .Where(x => x.ConsumableId != null)
                .OrderByDescending(x => x.Timestamp)
                .DistinctBy(x => x.ConsumableId)
                .Take(MaxRecent)
                .ToList();

            var items = new List<RecentItem>();
            foreach (var entry in latestPerConsumable)
            {
                var consumable = await _consumables.Get(entry.ConsumableId!.Value);
                if (consumable == null) continue;

                var amount = entry.AmountGrams ?? 100;
                var kcal = entry.CaloriesConsumed ?? consumable.GetNutrition(amount).Calories;
                items.Add(new RecentItem(
                    consumable.Id,
                    consumable.Name,
                    consumable is Meal,
                    amount,
                    $"{ConsumableItemFactory.AmountText(consumable, amount)} · {Format.Number(kcal)} kcal"));
            }

            Recent.Replace(items);
            OnPropertyChanged(nameof(HasRecent));
        }

        private async Task SearchFoodAsync()
        {
            _main.CloseAddSheet();
            await _navigation.PushAsync<FoodSearchViewModel>();
        }

        private async Task QuickKcalAsync()
        {
            var kcal = await _dialogs.PromptNumberAsync("Quick kcal", "How many calories?");
            if (kcal == null) return;

            await _tracking.AddIntakeEntry(kcal.Value);
            _main.CloseAddSheet();
        }

        private async Task CustomMealAsync()
        {
            _main.CloseAddSheet();
            await _navigation.PushAsync<MealEditorViewModel>(vm => vm.StartNew());
        }

        private async Task ScanBarcodeAsync()
        {
            _main.CloseAddSheet();
            await _foodActions.ScanAndLogAsync();
        }

        private async Task ExerciseAsync()
        {
            _main.CloseAddSheet();
            await _navigation.PushAsync<LogExerciseViewModel>();
        }

        private async Task WeightAsync()
        {
            var kg = await _dialogs.PromptNumberAsync("Weight", "Your weight in kg.", _lastWeightKg);
            if (kg == null) return;
            if (kg > 700)
            {
                await _dialogs.AlertAsync("Weight", "That doesn't look like a weight in kg.");
                return;
            }

            await _tracking.AddWeightEntry(kg.Value);
            _main.CloseAddSheet();
        }

        private async Task AddRecentAsync(RecentItem item)
        {
            var consumable = await _consumables.Get(item.ConsumableId);
            if (consumable == null) return;

            await _tracking.AddIntakeEntry(consumable, item.Amount);
            _main.CloseAddSheet();
        }
    }
}
