using ApplicationLibrary.Persistence.Goals;
using Domain.Tracking;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFGoalRepository : IGoalRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFGoalRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<UserGoals?> Get()
        {
            var entity = await _dbContext.Goals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == GoalsEntity.SingletonId);
            return entity?.ToDomain();
        }

        public async Task<IReadOnlyList<GoalSnapshot>> GetHistory()
        {
            var rows = await _dbContext.GoalHistory.AsNoTracking().OrderBy(x => x.EffectiveFrom).ToListAsync();
            return rows.Select(x => new GoalSnapshot(x.EffectiveFrom, x.ToDomain())).ToList();
        }

        public async Task<bool> Save(UserGoals goals, DateTime effectiveFrom)
        {
            try
            {
                var entity = await _dbContext.Goals.FirstOrDefaultAsync(x => x.Id == GoalsEntity.SingletonId);
                if (entity == null)
                {
                    entity = new GoalsEntity();
                    _dbContext.Goals.Add(entity);
                }
                entity.CopyFrom(goals);

                // One snapshot per day: the last change of a day is what applied that day.
                var date = effectiveFrom.Date;
                var snapshot = await _dbContext.GoalHistory.FirstOrDefaultAsync(x => x.EffectiveFrom == date);
                if (snapshot == null)
                {
                    snapshot = new GoalHistoryEntity { EffectiveFrom = date };
                    _dbContext.GoalHistory.Add(snapshot);
                }
                snapshot.CopyFrom(goals);
                await _dbContext.SaveChangesAsync();
                _dbContext.ChangeTracker.Clear();
                return true;
            }
            catch (Exception)
            {
                _dbContext.ChangeTracker.Clear();
                return false;
            }
        }
    }
}
