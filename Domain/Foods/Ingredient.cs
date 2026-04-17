using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Foods
{
    public class Ingredient
    {
        public Consumable Consumable { get; set; }
        public decimal Grams { get; set; }
        public Ingredient(Consumable consumable, decimal grams)
        {
            Consumable = consumable;
            Grams = grams;
        }
    }
}
