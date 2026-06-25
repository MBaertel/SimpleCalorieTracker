using CalorieTracker.Application.Common;
using CalorieTracker.Application.Tracking;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels
{
    public class WeightEntryPageViewModel
    {
        private readonly ITrackingService _trackingService;

        public DateTime Date { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public int Weight { get; set; }
        public string Note { get; set; }

        public ICommand SaveEntryCommand { get; set; }

        public WeightEntryPageViewModel(ITrackingService trackingService)
        {
            _trackingService = trackingService;
            SaveEntryCommand = new RelayCommand(x => LogEntry());
        }

        public async Task LogEntry()
        {
            await _trackingService.LogWeightAsync(new LogWeightCommand(Weight,Date.Date + TimeOfDay,Note));
        }
    }
}
