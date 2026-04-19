using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories
{
    public interface IScheduleRespository
    {
        Task<WeeklySchedule> GetSchedule(Guid id);
        Task<List<WeeklySchedule>> GetWeeklySchedules();

        Task<bool> InsertSchedule(WeeklySchedule schedule);
        Task<bool> DeleteSchedule(Guid id);
        Task<bool> DeleteSchedule(WeeklySchedule schedule);
    }
}
