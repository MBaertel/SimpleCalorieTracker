using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Application.Foods;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels
{
    public class SelectConsumablePageViewModel : ViewModelBase
    {
        private readonly IFoodService _foodService;
        private readonly IConsumableRepository _consumableRepository;
        private readonly IEventBus _eventBus;

        public ObservableCollection<Consumable> Foods { get; } = [];

        private string searchText = string.Empty;
        public string SearchText
        {
            get => searchText;
            set => SetProperty(ref searchText, value);
        }

        public ICommand SearchCommand { get; }
        public ICommand SelectFoodCommand { get; }

        public SelectConsumablePageViewModel(
            IFoodService foodService,
            IConsumableRepository consumableRepository,
            IEventBus eventBus)
        {
            _foodService = foodService;
            _consumableRepository = consumableRepository;
            _eventBus = eventBus;

            SearchCommand = new RelayCommand(async x => await SearchAsync());
            SelectFoodCommand = new RelayCommand(async x => await SelectFoodAsync((Consumable)x));
        }

        public async Task InitializeAsync()
        {
            Foods.Clear();

            // Initial load
            var consumables = await _consumableRepository.SearchAsync(string.Empty);

            foreach (var consumable in consumables)
            {
                Foods.Add(consumable);
            }
        }

        private async Task SearchAsync()
        {
            var results = await _foodService.SearchAsync(
                new SearchFoodsQuery(Name: SearchText));

            Foods.Clear();

            foreach (var food in results)
            {
                Foods.Add(food.Consumable);
            }
        }

        private async Task SelectFoodAsync(Consumable food)
        {
            await _eventBus.PublishAsync(new ConsumableSelected(food));
        }
    }
}
