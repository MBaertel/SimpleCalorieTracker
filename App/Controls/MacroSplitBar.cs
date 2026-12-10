namespace App.Controls
{
    /// <summary>Thin bar split into protein / carbs / fat shares (relative values, any scale).</summary>
    public class MacroSplitBar : DrawnView
    {
        public static readonly BindableProperty ProteinProperty = Create<MacroSplitBar, double>(nameof(Protein), 0.0);
        public static readonly BindableProperty CarbsProperty = Create<MacroSplitBar, double>(nameof(Carbs), 0.0);
        public static readonly BindableProperty FatProperty = Create<MacroSplitBar, double>(nameof(Fat), 0.0);
        public static readonly BindableProperty ProteinColorProperty = Create<MacroSplitBar, Color>(nameof(ProteinColor), Colors.Blue);
        public static readonly BindableProperty CarbsColorProperty = Create<MacroSplitBar, Color>(nameof(CarbsColor), Colors.Orange);
        public static readonly BindableProperty FatColorProperty = Create<MacroSplitBar, Color>(nameof(FatColor), Colors.Purple);
        public static readonly BindableProperty EmptyColorProperty = Create<MacroSplitBar, Color>(nameof(EmptyColor), Colors.LightGray);

        public MacroSplitBar()
        {
            HeightRequest = 5;
        }

        public double Protein { get => (double)GetValue(ProteinProperty); set => SetValue(ProteinProperty, value); }
        public double Carbs { get => (double)GetValue(CarbsProperty); set => SetValue(CarbsProperty, value); }
        public double Fat { get => (double)GetValue(FatProperty); set => SetValue(FatProperty, value); }
        public Color ProteinColor { get => (Color)GetValue(ProteinColorProperty); set => SetValue(ProteinColorProperty, value); }
        public Color CarbsColor { get => (Color)GetValue(CarbsColorProperty); set => SetValue(CarbsColorProperty, value); }
        public Color FatColor { get => (Color)GetValue(FatColorProperty); set => SetValue(FatColorProperty, value); }
        public Color EmptyColor { get => (Color)GetValue(EmptyColorProperty); set => SetValue(EmptyColorProperty, value); }

        public override void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var radius = dirtyRect.Height / 2;
            var total = Protein + Carbs + Fat;

            canvas.SaveState();
            var clip = new PathF();
            clip.AppendRoundedRectangle(dirtyRect, radius);
            canvas.ClipPath(clip);

            if (total <= 0)
            {
                canvas.FillColor = EmptyColor;
                canvas.FillRectangle(dirtyRect);
                canvas.RestoreState();
                return;
            }

            var x = dirtyRect.X;
            foreach (var (value, color) in new[] { (Protein, ProteinColor), (Carbs, CarbsColor), (Fat, FatColor) })
            {
                var width = (float)(dirtyRect.Width * value / total);
                canvas.FillColor = color;
                canvas.FillRectangle(x, dirtyRect.Y, width, dirtyRect.Height);
                x += width;
            }

            canvas.RestoreState();
        }
    }
}
