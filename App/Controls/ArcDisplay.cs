using App.Drawables;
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
        private readonly ArcDrawable _drawable = new();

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

        public static readonly BindableProperty StartAngleProperty =
            BindableProperty.Create(
                nameof(StartAngle),
                typeof(double),
                typeof(ArcDisplay),
                0.0,
                propertyChanged: OnStartAngleChanged);

        public static readonly BindableProperty EndAngleProperty =
            BindableProperty.Create(
                nameof(EndAngle),
                typeof(double),
                typeof(ArcDisplay),
                0.0,
                propertyChanged: OnEndAngleChanged);

        public static readonly BindableProperty StrokeWidthProperty =
            BindableProperty.Create(
                nameof(StrokeWidth),
                typeof(double),
                typeof(ArcDisplay),
                0.0,
                propertyChanged: OnStrokeWidthChanged);

        public static readonly BindableProperty ArcBackgroundColorProperty =
            BindableProperty.Create(
                nameof(BackgroundColor),
                typeof(Color),
                typeof(ArcDisplay),
                Colors.Transparent,
                propertyChanged: OnArcBackgroundColorChanged);

        public static readonly BindableProperty StrokeColorProperty =
            BindableProperty.Create(
                nameof(StrokeColor),
                typeof(Color),
                typeof(ArcDisplay),
                Colors.Black,
                propertyChanged: OnStrokeColorChanged);

        public static readonly BindableProperty OverloadStrokeColorProperty =
            BindableProperty.Create(
                nameof(OverloadStrokeColor),
                typeof(Color),
                typeof(ArcDisplay),
                Colors.Red,
                propertyChanged: OnStrokeColorChanged);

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

        public double StartAngle
        {
            get => (double)GetValue(StartAngleProperty);
            set => SetValue(StartAngleProperty, value);
        }

        public double EndAngle
        {
            get => (double)GetValue(EndAngleProperty);
            set => SetValue(EndAngleProperty, value);
        }

        public double StrokeWidth
        {
            get => (double)GetValue(StrokeWidthProperty);
            set => SetValue(StrokeWidthProperty, value);
        }

        public Color ArcBackgroundColor
        {
            get => (Color)GetValue(ArcBackgroundColorProperty);
            set => SetValue(ArcBackgroundColorProperty, value);
        }

        public Color StrokeColor
        {
            get => (Color)GetValue(StrokeColorProperty);
            set => SetValue(StrokeColorProperty, value);
        }

        public Color OverloadStrokeColor
        {
            get => (Color)GetValue(OverloadStrokeColorProperty);
            set => SetValue(OverloadStrokeColorProperty, value);
        }

        private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            view._drawable.Progress = (float)Math.Clamp(view.Value / view.MaxValue, 0, 1);
            view._drawable.StrokeColor = view.Value <= view.MaxValue ? view.StrokeColor : view.OverloadStrokeColor;
            view.Invalidate();
        }

        private static void OnStartAngleChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            var value = (double)newValue;
            view._drawable.StartAngle = (float)value;
        }

        private static void OnEndAngleChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            var value = (double)newValue;
            view._drawable.EndAngle = (float)value;
        }

        private static void OnStrokeWidthChanged(BindableObject bindable,object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            var value = (double)newValue;
            view._drawable.StrokeThickness = (float)value;
        }

        private static void OnArcBackgroundColorChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            view._drawable.BackgroundColor = (Color)newValue;
            view.Invalidate();
        }

        private static void OnStrokeColorChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (ArcDisplay)bindable;
            view._drawable.StrokeColor = view.Value <= view.MaxValue ? view.StrokeColor : view.OverloadStrokeColor;
            view.Invalidate();
        }
    }
}
