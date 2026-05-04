using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Utils
{
    public class LambdaConverter : IValueConverter
    {
        private readonly Func<object?,Type,object?,object> _convertFunc;
        private readonly Func<object?, Type, object?, object>? _convertBackFunc;

        public LambdaConverter(Func<object?, Type, object?, object> convertFunc, Func<object?, Type, object?, object>? convertBackFunc = null)
        {
            _convertFunc = convertFunc;
            _convertBackFunc = convertBackFunc ?? null;
        }

        public LambdaConverter(Func<object?,object> convertFunc,Func<object?,object>? convertBackFunc = null)
        {
            _convertFunc = (x, y, z) => convertFunc(x);
            _convertBackFunc = convertBackFunc != null ?
                (x, y, z) => convertBackFunc(x) : null;
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return _convertFunc(value,targetType,parameter);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (_convertBackFunc == null) throw new InvalidOperationException();
            return _convertBackFunc(value, targetType, parameter);
        }
    }
}
