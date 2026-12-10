using ApplicationLibrary.Persistence.Health;
using Domain.Health;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFHealthProfileRepository : IHealthProfileRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFHealthProfileRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<HealthProfile?> Get()
        {
            var entity = await _dbContext.HealthProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == HealthProfileEntity.SingletonId);
            return entity?.ToDomain();
        }

        public async Task<bool> Save(HealthProfile profile)
        {
            try
            {
                var entity = await _dbContext.HealthProfiles.FirstOrDefaultAsync(x => x.Id == HealthProfileEntity.SingletonId);
                if (entity == null)
                {
                    entity = new HealthProfileEntity();
                    _dbContext.HealthProfiles.Add(entity);
                }
                entity.CopyFrom(profile);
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
