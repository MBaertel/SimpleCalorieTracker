using CalorieTracker.Application.Common;
using CalorieTracker.Application.Tracking;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels
{
    public class ExcersizeEntryPageViewModel
    {
        private readonly ITrackingService _trackingService;

        public string Title { get; set; }
        public int CaloriesBurned { get; set; }

        public string Note { get; set; }
        public ICommand SaveEntryCommand { get; set; }

        public ExcersizeEntryPageViewModel(ITrackingService trackingService)
        {
            _trackingService = trackingService;
            SaveEntryCommand = new RelayCommand(x => LogEntry());
        }

        public async Task LogEntry()
        {
            await _trackingService.LogExerciseAsync(new LogExerciseCommand(CaloriesBurned, Title, DateTime.Now, Note));
        }
    }
}
