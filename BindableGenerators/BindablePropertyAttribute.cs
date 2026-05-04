namespace BindableGenerators
{
    [AttributeUsage(AttributeTargets.Property)]
    public class BindablePropertyAttribute : Attribute
    {
        public BindingMode BindingMode { get; set; } = BindingMode.OneWay;
        public string OnChanged { get; set; }
    }
}
