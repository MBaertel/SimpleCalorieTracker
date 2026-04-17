using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class ConsumableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string ImageUri { get; set; }

        public ConsumableType ConsumableType { get; set; }

        public NutritionEntity Nutrition { get; set; }
        public List<IngredientEntity> IngredientEntities { get; set; }
    }
}
