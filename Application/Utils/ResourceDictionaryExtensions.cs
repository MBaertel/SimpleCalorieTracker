using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Utils
{
    public static class ResourceDictionaryExtensions
    {
        public static void AddConverter(this ResourceDictionary dict,string key,Func<object?,object> convertFunc)
        {
            var converter = new LambdaConverter(convertFunc);
            dict.Add(key,converter);
        }

        public static void AddConverter<TIn,TOut>(this ResourceDictionary dict,string key,Func<TIn,TOut> typedConvertFunc)
        {
            Func<object?, object> untypedConvertFunc = (x) => (TOut)typedConvertFunc((TIn)x);
            var converter = new LambdaConverter(untypedConvertFunc);
            dict.Add(key, converter);
        }
    }
}
