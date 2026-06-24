using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Domain.Foods;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels
{
    public class IntakeEntryPageViewModel : ViewModelBase
    {
        private readonly ITrackingService _trackingService;
        private readonly IEventBus _eventBus;


        private Consumable? consumable;
        public Consumable? Consumable
        {
            get => consumable;
            set => SetProperty(ref consumable, value);
        }

        public decimal AmountGrams { get; set; }
        public decimal CaloriesConsumed { get; set; }
        public ICommand SaveEntryCommand { get; }

        public IntakeEntryPageViewModel(ITrackingService trackingService,IEventBus eventBus)
        {
            _trackingService = trackingService;
            _eventBus = eventBus;

            _eventBus.Subscribe<ConsumableSelected>(x => SelectConsumable(x.Consumable));

            SaveEntryCommand = new RelayCommand(x => LogEntry());
        }

        public async Task LogEntry()
        {
            await _trackingService.LogIntakeAsync(new LogIntakeCommand(CaloriesConsumed,AmountGrams,Consumable?.Id,DateTime.Now));
        }

        public async Task SelectConsumable(Consumable consumable)
        {
            Consumable = consumable;
        }
    }
}
