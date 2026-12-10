namespace App.Controls
{
    /// <summary>
    /// Draws a stroke icon from <see cref="Icons"/> (24x24 grid) in a themeable colour.
    /// </summary>
    public class IconView : DrawnView
    {
        public static readonly BindableProperty DataProperty = BindableProperty.Create(
            nameof(Data), typeof(string), typeof(IconView), null,
            propertyChanged: (b, _, n) =>
            {
                var view = (IconView)b;
                view._path = string.IsNullOrWhiteSpace((string?)n) ? null : PathBuilder.Build((string)n);
                view.Invalidate();
            });

        public static readonly BindableProperty ColorProperty = Create<IconView, Color>(nameof(Color), Colors.Black);
        public static readonly BindableProperty StrokeWidthProperty = Create<IconView, double>(nameof(StrokeWidth), 2.0);

        private PathF? _path;

        public IconView()
        {
            WidthRequest = 24;
            HeightRequest = 24;
        }

        public string? Data
        {
            get => (string?)GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        public Color Color
        {
            get => (Color)GetValue(ColorProperty);
            set => SetValue(ColorProperty, value);
        }

        /// <summary>Stroke width in icon-grid units (the grid is 24 wide).</summary>
        public double StrokeWidth
        {
            get => (double)GetValue(StrokeWidthProperty);
            set => SetValue(StrokeWidthProperty, value);
        }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (_path == null) return;

            var scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / 24f;
            canvas.SaveState();
            canvas.Translate(dirtyRect.Center.X - 12 * scale, dirtyRect.Center.Y - 12 * scale);
            canvas.Scale(scale, scale);
            canvas.StrokeColor = Color;
            canvas.StrokeSize = (float)StrokeWidth;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(_path);
            canvas.RestoreState();
        }
    }
}
