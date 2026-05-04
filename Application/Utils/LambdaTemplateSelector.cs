using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Utils
{
    public class LambdaTemplateSelector : DataTemplateSelector
    {
        private Func<object, BindableObject, DataTemplate> _selectFunc;

        public LambdaTemplateSelector(Func<object, BindableObject, DataTemplate> selectFunc)
        {
            _selectFunc = selectFunc;
        }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            if (_selectFunc == null) throw new InvalidOperationException();

            return _selectFunc(item,container);
        }
    }
}
