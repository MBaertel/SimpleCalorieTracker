using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace App.Drawables
{
    public class ArcDrawable : IDrawable
    {
        public float Progress { get; set; } = 0;

        public float StartAngle { get; set; } = 345;
        public float EndAngle { get; set; } = 195;

        public float StrokeThickness { get; set; } = 2;
        public Color StrokeColor { get; set; } = Colors.Orange;
        public Color BackgroundColor { get; set; } = Colors.LightGray;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float centerX = dirtyRect.Center.X;
            float centerY = dirtyRect.Center.Y;
            float radius = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2 - StrokeThickness;

            canvas.StrokeSize = StrokeThickness;
            canvas.StrokeLineCap = LineCap.Butt;

            canvas.StrokeColor = BackgroundColor;
            canvas.DrawArc(
                centerX - radius,
                centerY - radius,
                radius * 2,
                radius * 2,
                StartAngle,
                EndAngle,
                false,
                false);

            canvas.StrokeColor = StrokeColor;

            var dif = StartAngle > EndAngle ?
                360 - (StartAngle - EndAngle) :
                EndAngle - StartAngle;

            canvas.DrawArc(
                centerX - radius,
                centerY - radius,
                radius * 2,
                radius * 2,
                EndAngle,
                EndAngle - dif * Progress,
                true,
                false);
        }
    }
}
