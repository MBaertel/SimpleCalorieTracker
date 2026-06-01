using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using System.Text;
using SKSvg = SkiaSharp.Extended.Svg.SKSvg;

namespace App.Controls
{
    public partial class MultitoneSvgView : ContentView
    {
        private readonly SKCanvasView _canvas;
        private readonly SKSvg _svg = new();

        private string? _baseSvgText;
        private SKPicture? _picture;

        public MultitoneSvgView()
        {
            MinimumHeightRequest = 20;
            MinimumWidthRequest = 20;

            _canvas = new SKCanvasView();
            _canvas.PaintSurface += OnPaintSurface;
            Content = _canvas;
        }

        // ---------- Bindable Properties ----------

        public static readonly BindableProperty SourceProperty =
            BindableProperty.Create(
                nameof(Source),
                typeof(string),
                typeof(MultitoneSvgView),
                propertyChanged: OnSourceChanged);

        public static readonly BindableProperty ColorPrimaryProperty =
            BindableProperty.Create(
                nameof(ColorPrimary),
                typeof(Color),
                typeof(MultitoneSvgView),
                Colors.Black,
                propertyChanged: OnColorsChanged);

        public static readonly BindableProperty ColorSecondaryProperty =
            BindableProperty.Create(
                nameof(ColorSecondary),
                typeof(Color),
                typeof(MultitoneSvgView),
                Colors.Transparent,
                propertyChanged: OnColorsChanged);

        public static readonly BindableProperty ColorTertiaryProperty =
            BindableProperty.Create(
                nameof(ColorTertiary),
                typeof(Color),
                typeof(MultitoneSvgView),
                Colors.Transparent,
                propertyChanged: OnColorsChanged);

        public string? Source
        {
            get => (string?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public Color ColorPrimary
        {
            get => (Color)GetValue(ColorPrimaryProperty);
            set => SetValue(ColorPrimaryProperty, value);
        }

        public Color ColorSecondary
        {
            get => (Color)GetValue(ColorSecondaryProperty);
            set => SetValue(ColorSecondaryProperty, value);
        }

        public Color ColorTertiary
        {
            get => (Color)GetValue(ColorTertiaryProperty);
            set => SetValue(ColorTertiaryProperty, value);
        }

        // ---------- Property Change Handlers ----------

        private static void OnSourceChanged(BindableObject bindable, object? oldValue, object? newValue)
        {
            var view = (MultitoneSvgView)bindable;
            _ = view.LoadSvgAsync();
        }

        private static void OnColorsChanged(BindableObject bindable, object? oldValue, object? newValue)
        {
            var view = (MultitoneSvgView)bindable;
            view.RebuildPicture();
        }

        // ---------- SVG Pipeline ----------

        private async Task LoadSvgAsync()
        {
            if (string.IsNullOrWhiteSpace(Source))
                return;

            using var stream = await FileSystem.OpenAppPackageFileAsync(Source);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            _baseSvgText = await reader.ReadToEndAsync();

            RebuildPicture();
        }

        private void RebuildPicture()
        {
            if (_baseSvgText is null)
                return;

            var coloredSvg = ApplyColors(
                _baseSvgText,
                ColorPrimary,
                ColorSecondary,
                ColorTertiary);

            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(coloredSvg));
            _svg.Load(ms);
            _picture = _svg.Picture;

            _canvas.InvalidateSurface();
        }

        // ---------- Rendering ----------

        private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
        {
            if (_picture is null)
                return;

            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            var bounds = _picture.CullRect;
            var scale = Math.Min(
                e.Info.Width / bounds.Width,
                e.Info.Height / bounds.Height);

            canvas.Save();

            canvas.Translate(
                (e.Info.Width - bounds.Width * scale) / 2,
                (e.Info.Height - bounds.Height * scale) / 2);

            canvas.Scale(scale);
            canvas.Translate(-bounds.Left, -bounds.Top);

            canvas.DrawPicture(_picture);

            canvas.Restore();
        }

        // ---------- Color Replacement ----------

        private static string ApplyColors(
            string svg,
            Color primary,
            Color secondary,
            Color tertiary)
        {
            return svg
                .Replace("#SVG_COLOR_PRIMARY", primary.ToHex())
                .Replace("#SVG_COLOR_SECONDARY", secondary.ToHex())
                .Replace("#SVG_COLOR_TERTIARY", tertiary.ToHex());
        }
    }
}

