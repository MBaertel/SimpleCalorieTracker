using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace App.Controls
{
    public class ArcDisplay : GraphicsView
    {
        private readonly CircleSegmentDrawable _drawable = new();

        public ArcDisplay()
        {
            Drawable = _drawable;
            HeightRequest = 150;
            WidthRequest = 150;
        }

        public static readonly BindableProperty ValueProperty =
    BindableProperty.Create(
        nameof(Value),
        typeof(double),
        typeof(ArcDisplay),
        0.0,
        propertyChanged: OnValueChanged);

        public static readonly BindableProperty MaxValueProperty =
            BindableProperty.Create(
                nameof(MaxValue),
                typeof(double),
                typeof(ArcDisplay),
                100.0,
                propertyChanged: OnValueChanged);

        public static readonly BindableProperty TextProperty =
            BindableProperty.Create(
                nameof(Text),
                typeof(string),
                typeof(ArcDisplay),
                "",
                propertyChanged: OnTextChanged);

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double MaxValue
        {
            get => (double)GetValue(MaxValueProperty);
            set => SetValue(MaxValueProperty, value);
        }

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            view._drawable.Progress = (float)Math.Clamp(view.Value / view.MaxValue, 0, 1);
            view.Invalidate();
        }

        private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            view._drawable.Text = (string)newValue;
            view.Invalidate();
        }

        private class CircleSegmentDrawable : IDrawable
        {
            public float Progress { get; set; } = 0;
            public float StrokeThickness { get; set; } = 2;
            public string Text { get; set; } = "";
            public Color StrokeColor { get; set; } = Colors.Orange;
            public Color BackgroundColor { get; set; } = Colors.LightGray;

            public void Draw(ICanvas canvas, RectF dirtyRect)
            {
                float centerX = dirtyRect.Center.X;
                float centerY = dirtyRect.Center.Y;
                float radius = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2 - StrokeThickness;

                canvas.StrokeSize = StrokeThickness;
                canvas.StrokeLineCap = LineCap.Round;

                // Background ring
                canvas.StrokeColor = BackgroundColor;
                canvas.DrawArc(
                    centerX - radius,
                    centerY - radius,
                    radius * 2,
                    radius * 2,
                    0,
                    360,
                    false,
                    false);

                // Progress arc (start at top)
                canvas.StrokeColor = StrokeColor;
                canvas.DrawArc(
                    centerX - radius,
                    centerY - radius,
                    radius * 2,
                    radius * 2,
                    -90,
                    360 * Progress,
                    false,
                    false);

                // Text
                canvas.FontSize = radius / 2.5f;
                canvas.FontColor = Colors.Black;

                canvas.DrawString(
                    Text,
                    centerX,
                    centerY,
                    HorizontalAlignment.Center);
            }
        }
    }
}
