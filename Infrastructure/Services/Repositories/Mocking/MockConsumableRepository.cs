using Domain.Foods;
using Infrastructure.Services.Repositories.Enum;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.Mocking
{
    public class MockConsumableRepository : IConsumableRepository
    {
        private Dictionary<Guid, Consumable> _consumables = new();

        public async Task<bool> DeleteConsumable(Consumable consumable)
        {
            if (_consumables.ContainsKey(consumable.Id))
                _consumables.Remove(consumable.Id);
            else
                return false;

            return true;
        }

        public async Task<bool> DeleteConsumbale(Guid id)
        {
            if (_consumables.ContainsKey(id))
                _consumables.Remove(id);
            else
                return false;

            return true;
        }

        public async Task<IEnumerable<Consumable>> GetByName(string name, StringComparisonType comparator = StringComparisonType.StarsWith)
        {
            return comparator switch
            {
                StringComparisonType.StarsWith => _consumables.Values.Where(x => x.Name.StartsWith(name)),
                StringComparisonType.EndsWith => _consumables.Values.Where(x => x.Name.EndsWith(name)),
                StringComparisonType.Contains => _consumables.Values.Where(x => x.Name.Contains(name)),
            };
        }

        public async Task<Consumable> GetConsumable(Guid id)
        {
            if (_consumables.TryGetValue(id, out var consumable))
                return consumable;
            else
                return null;

        }

        public async Task<Guid?> InsertConsumable(Consumable consumable)
        {
            _consumables.Add(consumable.Id, consumable);
            return consumable.Id;
        }

        public async Task<bool> UpdateConsumable(Consumable consumable)
        {
            _consumables[consumable.Id] = consumable;
            return true;
        }
    }
}
