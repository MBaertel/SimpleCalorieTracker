using CalorieTracker.Application.Common.Events;
using System.Collections.ObjectModel;
using CalorieTracker.Application.Common;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Application.Utils;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels;

public class HomePageViewModel : ViewModelBase
{
    private readonly IEventBus _eventBus;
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

    public int CaloriesConsumed => (int) (Summary?.TotalIntake.Calories ?? 0);
    public int CaloriesBurned => (int) (Summary?.CaloriesBurned ?? 0);
    public int NetCalories => (int) (Summary?.NetCalories ?? 0);
    public int TargetCalories => (int) (Summary?.Goal?.CalorieTarget ?? 1000);

    public ObservableCollection<TimeSeriesEntry> CalorieEvents { get; } = new();

    public ICommand LogIntakeCommand { get; }

    public HomePageViewModel(IEventBus eventBus,ITrackingService trackingService)
    {
        _eventBus = eventBus;
        _trackingService = trackingService;

        this.LogIntakeCommand = new RelayCommand(x => LogIntake(100));

        SubscribeToEvents();
        Task.Run(() => Init());
    }

    private void SubscribeToEvents()
    {
        _eventBus.Subscribe<IntakeLogged>(async _ => await RefreshAsync());
        _eventBus.Subscribe<ExerciseLogged>(async _ => await RefreshAsync());
        _eventBus.Subscribe<ScheduleUpdated>(async _ => await RefreshAsync());
    }

    private async Task Init()
    {
        Summary = await _trackingService.GetDailySummaryAsync(QueryUtils.CreateDailySummaryQuery());
    }

    public async Task RefreshAsync()
    {
        if(IsLoading) return;
        try
        {
            IsLoading = true;
            Summary = await _trackingService.GetDailySummaryAsync(QueryUtils.CreateDailySummaryQuery());
            CalorieEvents.Replace(Summary.Entries);
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task LogIntake(decimal calories)
    {
        await _trackingService.LogIntakeAsync(new LogIntakeCommand(calories));
    }
}
