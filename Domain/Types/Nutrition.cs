using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Types
{
    public struct Nutrition
    {
        public decimal Calories;
        public decimal Protein;
        public decimal Carbs;
        public decimal Fat;
        public decimal Sugar;
        public decimal Salt;
        public decimal Fiber;

        public Nutrition(decimal calories, decimal protein, decimal carbs, decimal fat, decimal sugar, decimal salt, decimal fiber)
        {
            Calories = calories;
            Protein = protein;
            Carbs = carbs;
            Fat = fat;
            Sugar = sugar;
            Salt = salt;
            Fiber = fiber;
        }

        public static Nutrition operator +(Nutrition a, Nutrition b) =>
            new Nutrition(
                    a.Calories + b.Calories,
                    a.Protein + b.Protein,
                    a.Carbs + b.Carbs,
                    a.Fat + b.Fat,
                    a.Sugar + b.Sugar,
                    a.Salt + b.Salt,
                    a.Fiber + b.Fiber
                );

        public static Nutrition operator *(Nutrition a, decimal b) =>
            new Nutrition(
                    a.Calories * b,
                    a.Protein * b,
                    a.Carbs * b,
                    a.Fat * b,
                    a.Sugar * b,
                    a.Salt * b,
                    a.Fiber * b
                );
    }
}
