using Presentation.Navigation;
using Presentation.Utils;
using ApplicationLibrary.TrackingService;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed class LogExerciseViewModel : ViewModelBase
    {
        private readonly ITrackingService _tracking;
        private readonly INavigationService _navigation;
        private string _name = string.Empty, _minutes = string.Empty, _calories = string.Empty;
        private string? _error;

        public LogExerciseViewModel(ITrackingService tracking, INavigationService navigation)
        {
            _tracking = tracking;
            _navigation = navigation;
            SaveCommand = new AsyncRelayCommand(SaveAsync);
        }

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }
        public string Calories { get => _calories; set => SetProperty(ref _calories, value); }
        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand SaveCommand { get; }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "What did you do?"; return; }

            int? minutes = null;
            if (!string.IsNullOrWhiteSpace(Minutes))
            {
                minutes = Parse.PositiveInt(Minutes);
                if (minutes == null) { Error = "Minutes must be a whole number above 0."; return; }
            }

            var calories = string.IsNullOrWhiteSpace(Calories) ? 0 : Parse.NonNegativeDecimal(Calories);
            if (calories == null) { Error = "Calories must be 0 or more."; return; }
            if (minutes == null && calories == 0) { Error = "Enter the duration, the calories burned, or both."; return; }

            await _tracking.AddExerciseEntry(Name, calories.Value, minutes);
            await _navigation.PopAsync();
        }
    }
}
