using Domain.Tracking;
using Infrastructure.Services.Repositories;
using Infrastructure.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace App.ViewModels
{
    public class MainPageViewModel : ViewModelBase
    {
        private readonly ITrackingRepository _trackingRepository;

        private DateTime _today;
        public DateTime Today
        {
            get => _today;
            set => SetProperty(ref _today, value);
        }

        private decimal _caloriesTotal;
        public decimal CaloriesTotal
        {
            get => _caloriesTotal;
            set => SetProperty(ref _caloriesTotal, value);
        }

        public ObservableCollection<IntakeEntry> IntakeEntries { get; set; } = new();
        public ObservableCollection<ExcersizeEntry> ExcersizeEntries { get; set; } = new();

        public MainPageViewModel(ITrackingRepository trackingRepository)
        {
            _trackingRepository = trackingRepository;
            Today = DateTime.Now;

            Init();
        }

        public async Task Init()
        {
            var intakeEntries = await _trackingRepository.GetIntakeEntries(Today.StartOfDay(), Today.EndOfDay());
            IntakeEntries.AddRange(intakeEntries);

            var excersizeEntries = await _trackingRepository.GetExcersizeEntries(Today.StartOfDay(), Today.EndOfDay());
            ExcersizeEntries.AddRange(excersizeEntries);

            CalculateCalories();

            IntakeEntries.CollectionChanged += CalorieEntriesChanged;
            ExcersizeEntries.CollectionChanged += CalorieEntriesChanged;
        }

        private void CalorieEntriesChanged(object? sender,NotifyCollectionChangedEventArgs? e)
        {
            if(e.NewItems?.Count != e.OldItems?.Count)
            {
                CalculateCalories();
            }
        }

        private void CalculateCalories()
        {
            CaloriesTotal = (IntakeEntries.Sum(x => x.CaloriesConsumed) - ExcersizeEntries.Sum(x => x.CaloriesBurned)) ?? 0;
        }
    }
}
