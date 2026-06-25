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
            set { 
                SetProperty(ref consumable, value);
                Title = value.Name;
            }
        }

        private string title;
        public string Title {
            get => title;
            set => SetProperty(ref title, value);
        }

        private decimal amountGrams;
        public decimal AmountGrams {
            get => amountGrams;
            set {
                SetProperty(ref amountGrams, value);
                if(Consumable != null)
                    CaloriesConsumed = Consumable.GetNutrition(value).Calories;
            }
        }

        private decimal caloriesConsumed;
        public decimal CaloriesConsumed {
            get => caloriesConsumed;
            set => SetProperty(ref caloriesConsumed, value);
        }

        public ICommand SelectConsumableCommand { get; }
        public ICommand SaveEntryCommand { get; }

        public IntakeEntryPageViewModel(ITrackingService trackingService,IEventBus eventBus)
        {
            _trackingService = trackingService;
            _eventBus = eventBus;

            SaveEntryCommand = new RelayCommand(async x => await LogEntry());
            _eventBus.Subscribe<ConsumableSelected>(x => SelectConsumable(x.Consumable));
        }

        public async Task LogEntry()
        {
            await _trackingService.LogIntakeAsync(new LogIntakeCommand(CaloriesConsumed,AmountGrams,Consumable?.Id,DateTime.Now,note: Consumable?.Name ?? Title));
        }

        public async Task SelectConsumable(Consumable consumable)
        {
            Consumable = consumable;
        }
    }
}
