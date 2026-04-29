using ApplicationLibrary.TrackingService;
using ApplicationLibrary.Utils;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Services;
using System.Windows.Input;

namespace App.ViewModels
{
    public class MainPageViewModel : ViewModelBase
    {
        private readonly IEventBus _eventBus;
        private readonly IDailySummaryService _dailySummaryService;
        private readonly ITrackingService _trackingService;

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
                OnPropertyChanged(nameof(TargetCalories));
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
        public int TargetCalories => Summary?.CalorieTarget ?? 1000;

        public ICommand LogIntakeCommand { get; }

        public MainPageViewModel(IEventBus eventBus, IDailySummaryService dailySummaryService,ITrackingService trackingService)
        {
            _eventBus = eventBus;
            _dailySummaryService = dailySummaryService;
            _trackingService = trackingService;

            SubscribeToEvents();
            Task.Run(() => Init());

            LogIntakeCommand = new RelayCommand(() => LogIntake(100));
        }

        private void SubscribeToEvents()
        {
            _eventBus.Subscribe<IntakeLogged>(async _ => await RefreshAsync());
            _eventBus.Subscribe<ExcersizeLogged>(async _ => await RefreshAsync());
        }

        private async Task Init()
        {
            Summary = await _dailySummaryService.GetDailySummaryAsync(DateTime.Now);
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

        public async Task LogIntake(decimal calories)
        {
            await _trackingService.AddIntakeEntry(calories);
        }
    }
}
