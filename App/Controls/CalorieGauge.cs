namespace App.Controls
{
    /// <summary>
    /// Half-circle budget gauge: a track arc, a progress arc and a knob at the progress end.
    /// Turns <see cref="OverColor"/> once <see cref="Value"/> exceeds <see cref="Maximum"/>.
    /// Laid out on the design's 300x168 grid and scaled to fit.
    /// </summary>
    public class CalorieGauge : DrawnView
    {
        private const float GridWidth = 300, GridHeight = 168, CenterX = 150, CenterY = 150, Radius = 130;

        public static readonly BindableProperty ValueProperty = Create<CalorieGauge, double>(nameof(Value), 0.0);
        public static readonly BindableProperty MaximumProperty = Create<CalorieGauge, double>(nameof(Maximum), 1.0);
        public static readonly BindableProperty ThicknessProperty = Create<CalorieGauge, double>(nameof(Thickness), 20.0);
        public static readonly BindableProperty TrackColorProperty = Create<CalorieGauge, Color>(nameof(TrackColor), Colors.LightGray);
        public static readonly BindableProperty ProgressColorProperty = Create<CalorieGauge, Color>(nameof(ProgressColor), Colors.Green);
        public static readonly BindableProperty OverColorProperty = Create<CalorieGauge, Color>(nameof(OverColor), Colors.OrangeRed);
        public static readonly BindableProperty KnobColorProperty = Create<CalorieGauge, Color>(nameof(KnobColor), Colors.White);

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
        public Color TrackColor { get => (Color)GetValue(TrackColorProperty); set => SetValue(TrackColorProperty, value); }
        public Color ProgressColor { get => (Color)GetValue(ProgressColorProperty); set => SetValue(ProgressColorProperty, value); }
        public Color OverColor { get => (Color)GetValue(OverColorProperty); set => SetValue(OverColorProperty, value); }
        public Color KnobColor { get => (Color)GetValue(KnobColorProperty); set => SetValue(KnobColorProperty, value); }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var scale = Math.Min(dirtyRect.Width / GridWidth, dirtyRect.Height / GridHeight);
            canvas.SaveState();
            canvas.Translate(dirtyRect.Center.X - GridWidth / 2 * scale, dirtyRect.Center.Y - GridHeight / 2 * scale);
            canvas.Scale(scale, scale);

            var fraction = Maximum <= 0 ? 0 : (float)Math.Clamp(Value / Maximum, 0, 1);
            var over = Value > Maximum;
            var color = over ? OverColor : ProgressColor;

            canvas.StrokeSize = (float)Thickness;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            canvas.StrokeColor = TrackColor;
            canvas.DrawPath(Arc(1));

            if (fraction > 0)
            {
                canvas.StrokeColor = color;
                canvas.DrawPath(Arc(fraction));
            }

            var knob = PointAt(fraction);
            canvas.FillColor = KnobColor;
            canvas.FillCircle(knob, 7);
            canvas.StrokeColor = color;
            canvas.StrokeSize = 4;
            canvas.DrawCircle(knob, 7);

            canvas.RestoreState();
        }

        private static PathF Arc(float fraction)
        {
            var path = new PathF(PointAt(0));
            var steps = Math.Max(2, (int)(96 * fraction));
            for (var i = 1; i <= steps; i++)
                path.LineTo(PointAt(fraction * i / steps));
            return path;
        }

        // Fraction 0 is the left end, 1 the right end, passing over the top.
        private static PointF PointAt(float fraction) => new(
            CenterX - Radius * MathF.Cos(MathF.PI * fraction),
            CenterY - Radius * MathF.Sin(MathF.PI * fraction));
    }
}
