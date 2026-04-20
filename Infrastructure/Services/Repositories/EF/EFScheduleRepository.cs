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
    public class EFScheduleRepository : IScheduleRespository
    {
        private readonly CalorieDbContext _dbContext;

        public EFScheduleRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> DeleteSchedule(Guid id)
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

        public Task<bool> DeleteSchedule(WeeklySchedule schedule)
        {
            return DeleteSchedule(schedule.Id);
        }

        public async Task<WeeklySchedule> GetSchedule(Guid id)
        {
            var entity = await _dbContext.Schedules
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null) return null;
            return entity.ToDomain();
        }

        public async Task<List<WeeklySchedule>> GetWeeklySchedules()
        {
            return await _dbContext.Schedules
                .AsNoTracking()
                .Select(x => x.ToDomain())
                .ToListAsync();
        }

        public async Task<bool> InsertSchedule(WeeklySchedule schedule)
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
