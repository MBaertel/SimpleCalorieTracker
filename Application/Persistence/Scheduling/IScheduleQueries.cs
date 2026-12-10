using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Scheduling
{
    public interface IScheduleQueries
    {
        Task<IReadOnlyList<WeeklySchedule>> GetAll();
    }
}
