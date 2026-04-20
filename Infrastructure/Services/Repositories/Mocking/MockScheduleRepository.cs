using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.Mocking
{
    public class MockScheduleRepository : IScheduleRespository
    {
        private Dictionary<Guid, WeeklySchedule> _schedules;
        public async Task<bool> DeleteSchedule(Guid id)
        {
            if (_schedules.ContainsKey(id))
                _schedules.Remove(id);
            else
                return false;

            return true;
        }

        public async Task<bool> DeleteSchedule(WeeklySchedule schedule)
        {
            return await DeleteSchedule(schedule.Id);
        }

        public async Task<WeeklySchedule> GetSchedule(Guid id)
        {
            if (_schedules.TryGetValue(id, out var schedule))
                return schedule;
            else
                return null;
        }

        public async Task<List<WeeklySchedule>> GetWeeklySchedules()
        {
            return _schedules.Values.ToList();
        }

        public async Task<bool> InsertSchedule(WeeklySchedule schedule)
        {
            _schedules[schedule.Id] = schedule;
            return true;
        }
    }
}
