using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Selectors
{
    [ContentProperty(nameof(Templates))]
    internal class TypeTemplateSelector : DataTemplateSelector
    {
        public IList<TypeTemplate> Templates { get; } = new List<TypeTemplate>();

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            if (item == null)
                return null;

            return Templates.FirstOrDefault(x => x.TargetType.IsInstanceOfType(item))?.Template;
        }
    }

    [ContentProperty(nameof(Template))]
    public class TypeTemplate
    {
        public Type TargetType { get; set; }
        public DataTemplate Template { get; set; }
    }
}
