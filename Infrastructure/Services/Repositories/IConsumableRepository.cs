using Domain.Foods;
using Domain.Types;
using Infrastructure.Services.Repositories.Enum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories
{
    public interface IConsumableRepository
    {
        Task<Consumable> GetConsumable(Guid id);
        Task<IEnumerable<Consumable>> GetByName(string name,StringComparisonType comparator = StringComparisonType.StarsWith);
        
        Task<Guid?> InsertConsumable(Consumable consumable);
        Task<bool> UpdateConsumable(Consumable consumable);
        Task<bool> DeleteConsumbale(Guid id);
        Task<bool> DeleteConsumable(Consumable consumable);
    }
}
