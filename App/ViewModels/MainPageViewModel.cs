using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Services;

namespace App.ViewModels
{
    public class MainPageViewModel : ViewModelBase
    {
        private readonly IEventBus _eventBus;
        private readonly IDailySummaryService _dailySummaryService;

        private DailySummary _dailySummary;
        public DailySummary Summary
        {
            get => _dailySummary;
            private set
            {
                _dailySummary = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CaloriesConsumed));
                OnPropertyChanged(nameof(CaloriesBurned));
                OnPropertyChanged(nameof(NetCalories));
            }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public int CaloriesConsumed => Summary?.CaloriesConsumed ?? 0;
        public int CaloriesBurned => Summary?.CaloriesBurned ?? 0;
        public int NetCalories => Summary?.NetCalories ?? 0;

        public MainPageViewModel(IEventBus eventBus, IDailySummaryService dailySummaryService)
        {
            _eventBus = eventBus;
            _dailySummaryService = dailySummaryService;
        }

        private void SubscribeToEvents()
        {
            _eventBus.Subscribe<IntakeLogged>(async _ => await RefreshAsync());
            _eventBus.Subscribe<ExcersizeLogged>(async _ => await RefreshAsync());
        }

        public async Task RefreshAsync()
        {
            try
            {
                IsLoading = true;
                Summary = await _dailySummaryService.GetDailySummaryAsync(DateTime.Today);
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
