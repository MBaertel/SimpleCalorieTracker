using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Scheduling
{
    /// <summary>
    /// Write side for schedules. For listing use <see cref="IScheduleQueries"/>.
    /// </summary>
    public interface IScheduleRepository
    {
        Task<WeeklySchedule?> Get(Guid id);
        Task<bool> Add(WeeklySchedule schedule);
        Task<bool> Delete(Guid id);
    }
}
