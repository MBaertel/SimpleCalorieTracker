using CalorieTracker.Domain.Foods;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CalorieTracker.MauiApp.Converters
{
    internal class ConsumableCalorieCounter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if(value is Consumable consumable)
            {
                var nutrition = consumable.GetNutrition(100);
                var calories = nutrition.Calories;
                return calories.ToString("F0");
            }
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
