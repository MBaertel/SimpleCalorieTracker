using Microsoft.Maui.Controls.Shapes;

namespace App.Controls
{
    /// <summary>
    /// Circular button showing one icon. Size, background and stroke come from styles
    /// (see Styles.xaml: CircleIconButton, SoftIconButton, ...).
    /// </summary>
    public class IconButton : TapBorder
    {
        public static readonly BindableProperty IconProperty = BindableProperty.Create(
            nameof(Icon), typeof(string), typeof(IconButton), null,
            propertyChanged: (b, _, n) => ((IconButton)b)._icon.Data = (string?)n);

        public static readonly BindableProperty IconColorProperty = BindableProperty.Create(
            nameof(IconColor), typeof(Color), typeof(IconButton), Colors.Black,
            propertyChanged: (b, _, n) => ((IconButton)b)._icon.Color = (Color)n);

        public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
            nameof(IconSize), typeof(double), typeof(IconButton), 20.0,
            propertyChanged: (b, _, n) => ((IconButton)b)._icon.WidthRequest = ((IconButton)b)._icon.HeightRequest = (double)n);

        public static readonly BindableProperty IconStrokeWidthProperty = BindableProperty.Create(
            nameof(IconStrokeWidth), typeof(double), typeof(IconButton), 2.0,
            propertyChanged: (b, _, n) => ((IconButton)b)._icon.StrokeWidth = (double)n);

        private readonly IconView _icon = new()
        {
            WidthRequest = 20,
            HeightRequest = 20,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        public IconButton()
        {
            StrokeShape = new Ellipse();
            Padding = 0;
            Content = _icon;
        }

        public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
        public Color IconColor { get => (Color)GetValue(IconColorProperty); set => SetValue(IconColorProperty, value); }
        public double IconSize { get => (double)GetValue(IconSizeProperty); set => SetValue(IconSizeProperty, value); }
        public double IconStrokeWidth { get => (double)GetValue(IconStrokeWidthProperty); set => SetValue(IconStrokeWidthProperty, value); }
    }
}
