using Microsoft.Maui.Controls;
using System.Windows.Input;

namespace App.Controls;

public partial class SvgImageButton : ContentView
{
    public static readonly BindableProperty SourceProperty =
        BindableProperty.Create(
            nameof(Source),
            typeof(string),
            typeof(SvgImageButton),
            default(string));

    public string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public static readonly BindableProperty ColorPrimaryProperty =
        BindableProperty.Create(
            nameof(ColorPrimary),
            typeof(Color),
            typeof(SvgImageButton),
            Colors.Black);

    public Color ColorPrimary
    {
        get => (Color)GetValue(ColorPrimaryProperty);
        set => SetValue(ColorPrimaryProperty, value);
    }

    public static readonly BindableProperty ColorSecondaryProperty =
        BindableProperty.Create(
            nameof(ColorSecondary),
            typeof(Color),
            typeof(SvgImageButton),
            Colors.Transparent);

    public Color ColorSecondary
    {
        get => (Color)GetValue(ColorSecondaryProperty);
        set => SetValue(ColorSecondaryProperty, value);
    }

    public static readonly BindableProperty ColorTertiaryProperty =
        BindableProperty.Create(
            nameof(ColorTertiary),
            typeof(Color),
            typeof(SvgImageButton),
            Colors.Transparent);

    public Color ColorTertiary
    {
        get => (Color)GetValue(ColorTertiaryProperty);
        set => SetValue(ColorTertiaryProperty, value);
    }

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(
            nameof(Command),
            typeof(ICommand),
            typeof(SvgImageButton));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(
            nameof(CommandParameter),
            typeof(object),
            typeof(SvgImageButton));

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public static readonly BindableProperty BorderColorProperty =
        BindableProperty.Create(
            nameof(BorderColor),
            typeof(Color),
            typeof(SvgImageButton),
            Colors.Gray);

    public Color BorderColor
    {
        get => (Color)GetValue(BorderColorProperty);
        set => SetValue(BorderColorProperty, value);
    }

    public static readonly BindableProperty BorderPaddingProperty =
        BindableProperty.Create(
            nameof(BorderPadding),
            typeof(int),
            typeof(SvgImageButton),
            5);

    public int BorderPadding
    {
        get => (int)GetValue(BorderPaddingProperty);
        set => SetValue(BorderPaddingProperty, value);
    }

    public event EventHandler Clicked;
 
	public SvgImageButton()
	{
		InitializeComponent();

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTap;
        GestureRecognizers.Add(tap);
	}

    private void OnTap(object? sender,TappedEventArgs e)
    {
        if(!IsEnabled) return;
        if(Command?.CanExecute(CommandParameter) == true)
            Command.Execute(CommandParameter);
        Clicked?.Invoke(this, e);
    }
}