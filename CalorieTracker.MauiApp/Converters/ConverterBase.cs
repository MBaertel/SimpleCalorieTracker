using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CalorieTracker.MauiApp.Converters
{
    public abstract class ConverterBase<TIn,TOut> : IValueConverter
    {
        public abstract TOut ConvertTyped(TIn value, object? parameter,CultureInfo culture);
        public abstract TIn ConvertBackTyped(TOut value, object? parameter, CultureInfo culture);

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if(value is TIn typedValue)
            {
                return ConvertTyped(typedValue, parameter, culture);
            }
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if(value is TOut typedValue)
            {
                return ConvertBackTyped(typedValue, parameter, culture);
            }
            return null;
        }
    }
}
