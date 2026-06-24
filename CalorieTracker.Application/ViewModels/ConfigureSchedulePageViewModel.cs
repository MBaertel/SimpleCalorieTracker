using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Application.Preferences;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.ViewModels
{
    public class ConfigureSchedulePageViewModel : ViewModelBase
    {
        private readonly IScheduleRepository _scheduleRepository;
        private readonly IPreferenceManager _preferenceManager;
        private readonly IEventBus _eventBus;

        public WeeklySchedule Schedule { get; set; }

        public decimal Monday { get; set; }
        public decimal Tuesday { get; set; }
        public decimal Wednesday { get; set; }
        public decimal Thursday { get; set; }
        public decimal Friday { get; set; }
        public decimal Saturday { get; set; }
        public decimal Sunday { get; set; }

        public ICommand SaveScheduleCommand { get; }

        public ConfigureSchedulePageViewModel(IScheduleRepository scheduleRepository, IPreferenceManager preferenceManager, IEventBus eventBus)
        {
            _scheduleRepository = scheduleRepository;
            _preferenceManager = preferenceManager;
            _eventBus = eventBus;

            SaveScheduleCommand = new RelayCommand(async (x) => await SaveSchedule());

            Task.Run(() => Refresh()).Wait();
        }

        public async Task Refresh()
        {
            var scheduleId = await _preferenceManager.GetActiveScheduleId();

            if (scheduleId.HasValue)
            {
                Schedule = await _scheduleRepository.GetSchedule(scheduleId.Value);
                if (Schedule == null)
                    Schedule = new WeeklySchedule("default");
            }  
            else
            {
                Schedule = new WeeklySchedule("default");
                await _preferenceManager.SetActiveScheduleId(Schedule.Id);
            }

            Monday = Schedule.DailyGoals[DayOfWeek.Monday];
            Tuesday = Schedule.DailyGoals[DayOfWeek.Tuesday];
            Wednesday = Schedule.DailyGoals[DayOfWeek.Wednesday];
            Thursday = Schedule.DailyGoals[DayOfWeek.Thursday];
            Friday = Schedule.DailyGoals[DayOfWeek.Friday];
            Saturday = Schedule.DailyGoals[DayOfWeek.Saturday];
            Sunday = Schedule.DailyGoals[DayOfWeek.Sunday];
        }

        public async Task SaveSchedule()
        {
            Schedule.DailyGoals[DayOfWeek.Monday] = Monday;
            Schedule.DailyGoals[DayOfWeek.Tuesday] = Tuesday;
            Schedule.DailyGoals[DayOfWeek.Wednesday] = Wednesday;
            Schedule.DailyGoals[DayOfWeek.Thursday] = Thursday;
            Schedule.DailyGoals[DayOfWeek.Friday] = Friday;
            Schedule.DailyGoals[DayOfWeek.Saturday] = Saturday;
            Schedule.DailyGoals[DayOfWeek.Sunday] = Sunday;

            await _scheduleRepository.SaveScheduleAsync(Schedule);
            await _preferenceManager.SetActiveScheduleId(Schedule.Id);
            await _eventBus.PublishAsync(new ScheduleUpdated(Schedule));
        }
    }
}
