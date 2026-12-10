using ApplicationLibrary.Persistence.Health;
using Domain.Health;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFExerciseLibraryRepository : IExerciseLibraryRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFExerciseLibraryRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ExerciseDefinition?> Get(Guid id)
        {
            var entity = await _dbContext.ExerciseLibrary.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return entity?.ToDomain();
        }

        public async Task<bool> Add(ExerciseDefinition exercise)
        {
            try
            {
                var last = await _dbContext.ExerciseLibrary.MaxAsync(x => (int?)x.SortOrder) ?? -1;
                _dbContext.ExerciseLibrary.Add(ExerciseDefinitionEntity.From(exercise, last + 1));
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

        public async Task<bool> Update(ExerciseDefinition exercise)
        {
            try
            {
                var entity = await _dbContext.ExerciseLibrary.FirstOrDefaultAsync(x => x.Id == exercise.Id);
                if (entity == null) return false;
                entity.CopyFrom(exercise);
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
                return await _dbContext.ExerciseLibrary.Where(x => x.Id == id && !x.IsBuiltIn).ExecuteDeleteAsync() > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> SetFavourite(Guid id, bool isFavourite)
        {
            try
            {
                return await _dbContext.ExerciseLibrary.Where(x => x.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsFavourite, isFavourite)) > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
