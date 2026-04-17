using Domain.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Foods
{
    public abstract class Consumable
    {
        public Guid Id { get; protected set; }
        public string Name { get; protected set; }
        public string? Description { get; protected set; }
        public string ImageUri { get; protected set; }

        public Consumable(Guid id,string name,string? description,string imageUri)
        {
            Id = id;
            Name = name;
            Description = description;
            ImageUri = imageUri;
        }

        public abstract Nutrition GetNutrition(decimal grams);
    }
}
