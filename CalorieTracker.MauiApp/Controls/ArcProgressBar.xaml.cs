using App.Drawables;

namespace App.Controls;

public partial class ArcProgressBar : ContentView
{
    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(
            nameof(Value),
            typeof(double),
            typeof(ArcDisplay),
            0.0,
            propertyChanged: OnValueChanged);

    public static readonly BindableProperty MaxValueProperty =
        BindableProperty.Create(
            nameof(MaxValue),
            typeof(double),
            typeof(ArcDisplay),
            100.0,
            propertyChanged: OnValueChanged);

    public static readonly BindableProperty UnitProperty =
        BindableProperty.Create(
            nameof(Unit),
            typeof(string),
            typeof(ArcDisplay),
            "kcal");

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double MaxValue
    {
        get => (double)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    private string _displayText;
    public string DisplayText
    {
        get => _displayText;
        set
        {
            _displayText = value;
            OnPropertyChanged(nameof(DisplayText));
        }
    }

    public ArcProgressBar()
	{
		InitializeComponent();
	}

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ArcProgressBar)bindable;
        view.DisplayText = $"{Math.Round(view.Value, 0)} / {Math.Round(view.MaxValue, 0)}";

    }   
}