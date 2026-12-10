namespace App.Controls
{
    public enum BarState
    {
        WithinTarget,
        OverTarget,
        /// <summary>Not final yet (e.g. today).</summary>
        Pending
    }

    public sealed record ChartBar(double Value, BarState State);

    /// <summary>Bars coloured by target state, with a dashed target line.</summary>
    public class BarChart : DrawnView
    {
        public static readonly BindableProperty BarsProperty = Create<BarChart, IReadOnlyList<ChartBar>?>(nameof(Bars), null);
        public static readonly BindableProperty TargetProperty = Create<BarChart, double>(nameof(Target), 0.0);
        public static readonly BindableProperty WithinColorProperty = Create<BarChart, Color>(nameof(WithinColor), Colors.Green);
        public static readonly BindableProperty OverColorProperty = Create<BarChart, Color>(nameof(OverColor), Colors.OrangeRed);
        public static readonly BindableProperty PendingColorProperty = Create<BarChart, Color>(nameof(PendingColor), Colors.LightGray);
        public static readonly BindableProperty TargetLineColorProperty = Create<BarChart, Color>(nameof(TargetLineColor), Colors.Black);

        public BarChart()
        {
            HeightRequest = 120;
        }

        public IReadOnlyList<ChartBar>? Bars { get => (IReadOnlyList<ChartBar>?)GetValue(BarsProperty); set => SetValue(BarsProperty, value); }
        public double Target { get => (double)GetValue(TargetProperty); set => SetValue(TargetProperty, value); }
        public Color WithinColor { get => (Color)GetValue(WithinColorProperty); set => SetValue(WithinColorProperty, value); }
        public Color OverColor { get => (Color)GetValue(OverColorProperty); set => SetValue(OverColorProperty, value); }
        public Color PendingColor { get => (Color)GetValue(PendingColorProperty); set => SetValue(PendingColorProperty, value); }
        public Color TargetLineColor { get => (Color)GetValue(TargetLineColorProperty); set => SetValue(TargetLineColorProperty, value); }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var bars = Bars;
            if (bars == null || bars.Count == 0) return;

            const float bottomPadding = 5, topPadding = 8;
            var max = Math.Max(bars.Max(x => x.Value), Target) * 1.1;
            if (max <= 0) return;

            var plotHeight = dirtyRect.Height - bottomPadding - topPadding;
            float Y(double value) => (float)(dirtyRect.Bottom - bottomPadding - plotHeight * value / max);

            var slot = dirtyRect.Width / bars.Count;
            var barWidth = Math.Min(14f, slot * 0.62f);
            for (var i = 0; i < bars.Count; i++)
            {
                var bar = bars[i];
                if (bar.Value <= 0) continue;

                canvas.FillColor = bar.State switch
                {
                    BarState.OverTarget => OverColor,
                    BarState.Pending => PendingColor,
                    _ => WithinColor
                };
                var top = Y(bar.Value);
                var x = dirtyRect.X + slot * i + (slot - barWidth) / 2;
                canvas.FillRoundedRectangle(x, top, barWidth, dirtyRect.Bottom - bottomPadding - top, Math.Min(4, barWidth / 2));
            }

            if (Target > 0)
            {
                canvas.StrokeColor = TargetLineColor;
                canvas.StrokeSize = 1.5f;
                canvas.StrokeDashPattern = new float[] { 3, 4 };
                var y = Y(Target);
                canvas.DrawLine(dirtyRect.Left, y, dirtyRect.Right, y);
            }
        }
    }

    /// <summary>Line chart with three grid lines and a knob on the last point.</summary>
    public class LineChart : DrawnView
    {
        public static readonly BindableProperty ValuesProperty = Create<LineChart, IReadOnlyList<double>?>(nameof(Values), null);
        public static readonly BindableProperty LineColorProperty = Create<LineChart, Color>(nameof(LineColor), Colors.Blue);
        public static readonly BindableProperty GridColorProperty = Create<LineChart, Color>(nameof(GridColor), Colors.LightGray);
        public static readonly BindableProperty KnobColorProperty = Create<LineChart, Color>(nameof(KnobColor), Colors.White);

        public LineChart()
        {
            HeightRequest = 120;
        }

        public IReadOnlyList<double>? Values { get => (IReadOnlyList<double>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
        public Color LineColor { get => (Color)GetValue(LineColorProperty); set => SetValue(LineColorProperty, value); }
        public Color GridColor { get => (Color)GetValue(GridColorProperty); set => SetValue(GridColorProperty, value); }
        public Color KnobColor { get => (Color)GetValue(KnobColorProperty); set => SetValue(KnobColorProperty, value); }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.StrokeColor = GridColor;
            canvas.StrokeSize = 1;
            foreach (var f in new[] { 0.25f, 0.53f, 0.81f })
            {
                var gy = dirtyRect.Top + dirtyRect.Height * f;
                canvas.DrawLine(dirtyRect.Left, gy, dirtyRect.Right, gy);
            }

            var values = Values;
            if (values == null || values.Count == 0) return;

            const float inset = 8;
            var min = values.Min();
            var max = values.Max();
            var range = Math.Max(max - min, 0.5);
            var mid = (min + max) / 2;
            min = mid - range * 0.75;
            max = mid + range * 0.75;

            var stepX = values.Count > 1 ? (dirtyRect.Width - 2 * inset) / (values.Count - 1) : 0;
            PointF P(int i) => new(
                dirtyRect.Left + inset + stepX * i,
                (float)(dirtyRect.Top + inset + (dirtyRect.Height - 2 * inset) * (1 - (values[i] - min) / (max - min))));

            canvas.StrokeColor = LineColor;
            canvas.StrokeSize = 3;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            var path = new PathF(P(0));
            for (var i = 1; i < values.Count; i++)
                path.LineTo(P(i));
            canvas.DrawPath(path);

            var last = P(values.Count - 1);
            canvas.FillColor = KnobColor;
            canvas.FillCircle(last, 5);
            canvas.DrawCircle(last, 5);
        }
    }
}
