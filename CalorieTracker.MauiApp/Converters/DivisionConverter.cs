using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CalorieTracker.MauiApp.Converters
{
    /// <summary>
    /// Converter used for basic division
    /// </summary>
    public class DivisionConverter : ConverterBase<double, double>
    {
        public override double ConvertBackTyped(double value, object? parameter, CultureInfo culture)
        {
            double divisor = 2;
            if (parameter is string stringParam)
            {
                double.TryParse(stringParam, NumberStyles.Float, CultureInfo.InvariantCulture, out divisor);
            }
            if (parameter is int intParam)
            {
                divisor = (double)intParam;
            }

            return value * divisor;
        }

        public override double ConvertTyped(double value, object? parameter, CultureInfo culture)
        {
            double divisor = 2;
            if(parameter is string stringParam)
            {
                double.TryParse(stringParam,NumberStyles.Float,CultureInfo.InvariantCulture, out divisor);
            }
            if(parameter is int intParam)
            {
                divisor = (double)intParam;
            }

            return value / divisor;
        }
    }
}
