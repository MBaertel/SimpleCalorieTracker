using BindableGenerators;
using SkiaSharp;
using SkiaSharp.Extended.Svg;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using System.Windows.Input;

namespace App.Controls;

public class SvgImage : SKCanvasView
{
    private SkiaSharp.Extended.Svg.SKSvg _svg;

    [BindableProperty(OnChanged = nameof(OnValueChanged))]
    public string Source { get; set; }

    [BindableProperty(OnChanged = nameof(OnValueChanged))]
    public Color PrimaryColor { get; set; } = Colors.DarkGray;

    [BindableProperty(OnChanged = nameof(OnValueChanged))]
    public Color SecondaryColor { get; set; } = Colors.LightGray;

    [BindableProperty]
    public ICommand Command { get; set; }

    [BindableProperty]
    public object? CommandParameter { get; set; }

    public SvgImage()
    {
        EnableTouchEvents = true;
        PaintSurface += OnPaintSurface;
        
        this.Touch += (_, __) =>
        {
            if(Command?.CanExecute(CommandParameter) == true)
                Command.Execute(CommandParameter);
        };
    }

    private void LoadSvg()
    {
        if (string.IsNullOrWhiteSpace(Source)) return;

        _svg = new();
        using(var stream = FileSystem.OpenAppPackageFileAsync(Source).Result)
        {
            _svg.Load(stream);
        }
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear();

        if (_svg?.Picture == null)
            return;

        var info = e.Info;

        var scale = Math.Min(
            info.Width / _svg.Picture.CullRect.Width,
            info.Height / _svg.Picture.CullRect.Height);

        var matrix = SKMatrix.CreateScale(scale, scale);

        using var primaryPaint = new SKPaint
        {
            Color = PrimaryColor.ToSKColor()
        };

        using var secondaryPaint = new SKPaint
        {
            Color = SecondaryColor.ToSKColor()
        };

        canvas.Translate(
            (info.Width - _svg.Picture.CullRect.Width * scale) / 2,
            (info.Height - _svg.Picture.CullRect.Height * scale) / 2);

        canvas.DrawPicture(_svg.Picture, ref matrix);
    }

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var control = (SvgImage)bindable;
        control.LoadSvg();
        control.InvalidateSurface();
    }

}