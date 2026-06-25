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
    public class FoodPageViewModel : ViewModelBase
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

        public FoodPageViewModel(
            IFoodService foodService,
            IConsumableRepository consumableRepository)
        {
            _foodService = foodService;
            _consumableRepository = consumableRepository;

            SearchCommand = new RelayCommand(async x => await SearchAsync());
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
    }
}
