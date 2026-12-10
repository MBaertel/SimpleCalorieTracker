using ApplicationLibrary.Persistence.Supplements;
using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFSupplementRepository : ISupplementRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFSupplementRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Supplement?> Get(Guid id)
        {
            var entity = await _dbContext.Supplements.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return entity?.ToDomain();
        }

        public async Task<bool> Add(Supplement item)
        {
            try
            {
                var entity = new SupplementEntity();
                entity.CopyFrom(item);
                _dbContext.Supplements.Add(entity);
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

        public async Task<bool> Update(Supplement item)
        {
            try
            {
                var entity = await _dbContext.Supplements.FirstOrDefaultAsync(x => x.Id == item.Id);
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
                return await _dbContext.Supplements.Where(x => x.Id == id).ExecuteDeleteAsync() > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
