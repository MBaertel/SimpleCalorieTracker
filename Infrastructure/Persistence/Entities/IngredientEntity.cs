using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class IngredientEntity
    {
        public Guid Id { get; set; }
        public Guid MealId { get; set; }
        public Guid ConsumableId { get; set; }
        public decimal Grams { get; set; }
    }
}
