using ApplicationLibrary.Persistence.Exercise;
using Domain.Tracking;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFExercisePlanRepository : IExercisePlanRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFExercisePlanRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PlannedExercise?> Get(Guid id)
        {
            var entity = await _dbContext.PlannedExercises.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return entity?.ToDomain();
        }

        public async Task<bool> Add(PlannedExercise item)
        {
            try
            {
                var entity = new PlannedExerciseEntity();
                entity.CopyFrom(item);
                _dbContext.PlannedExercises.Add(entity);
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

        public async Task<bool> Update(PlannedExercise item)
        {
            try
            {
                var entity = await _dbContext.PlannedExercises.FirstOrDefaultAsync(x => x.Id == item.Id);
                if (entity == null) return false;
                entity.CopyFrom(item);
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

        public async Task<bool> Delete(Guid id)
        {
            try
            {
                return await _dbContext.PlannedExercises.Where(x => x.Id == id).ExecuteDeleteAsync() > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
