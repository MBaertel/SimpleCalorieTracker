using ApplicationLibrary.Persistence.Scheduling;
using Domain.Tracking;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFScheduleRepository : IScheduleRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFScheduleRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> Delete(Guid id)
        {
            try
            {
                var schedule = await _dbContext.Schedules
                    .FirstOrDefaultAsync(x => x.Id == id);

                _dbContext.Schedules.Remove(schedule);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<WeeklySchedule?> Get(Guid id)
        {
            var entity = await _dbContext.Schedules
                .AsNoTracking()
                .Include(x => x.Targets)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null) return null;
            return entity.ToDomain();
        }

        public async Task<bool> Add(WeeklySchedule schedule)
        {
            try
            {
                var entity = CreateScheduleEntity(schedule);
                _dbContext.Add(entity);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private ScheduleEntity CreateScheduleEntity(WeeklySchedule schedule)
        {
            var entity = new ScheduleEntity()
            {
                Id = schedule.Id,
                Name = schedule.Name,
                Description = schedule.Description,
            };
            foreach (var kvp in schedule.DailyGoals)
            {
                var entry = new ScheduleEntry()
                {
                    Day = kvp.Key,
                    ScheduleId = schedule.Id,
                    Target = kvp.Value,
                };
                entity.Targets.Add(entry);
            }

            return entity;
        }
    }
}
