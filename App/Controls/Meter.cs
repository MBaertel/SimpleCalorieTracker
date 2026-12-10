namespace App.Controls
{
    /// <summary>Rounded progress bar. Height comes from HeightRequest; corners are fully rounded.</summary>
    public class Meter : DrawnView
    {
        public static readonly BindableProperty ProgressProperty = Create<Meter, double>(nameof(Progress), 0.0);
        public static readonly BindableProperty TrackColorProperty = Create<Meter, Color>(nameof(TrackColor), Colors.LightGray);
        public static readonly BindableProperty FillColorProperty = Create<Meter, Color>(nameof(FillColor), Colors.Green);

        public Meter()
        {
            HeightRequest = 8;
        }

        /// <summary>0 to 1; values outside are clamped.</summary>
        public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
        public Color TrackColor { get => (Color)GetValue(TrackColorProperty); set => SetValue(TrackColorProperty, value); }
        public Color FillColor { get => (Color)GetValue(FillColorProperty); set => SetValue(FillColorProperty, value); }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var radius = dirtyRect.Height / 2;
            canvas.FillColor = TrackColor;
            canvas.FillRoundedRectangle(dirtyRect, radius);

            var progress = (float)Math.Clamp(Progress, 0, 1);
            if (progress <= 0) return;

            var width = Math.Max(dirtyRect.Height, dirtyRect.Width * progress);
            canvas.FillColor = FillColor;
            canvas.FillRoundedRectangle(new RectF(dirtyRect.X, dirtyRect.Y, width, dirtyRect.Height), radius);
        }
    }
}
