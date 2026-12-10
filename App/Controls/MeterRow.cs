using App.Theming;

namespace App.Controls
{
    /// <summary>
    /// "Title ........ value / target" with a meter underneath and an optional note.
    /// Used for macros, micronutrients and goals.
    /// </summary>
    public class MeterRow : ContentView
    {
        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(MeterRow), null,
            propertyChanged: (b, _, n) => ((MeterRow)b)._title.Text = (string?)n);

        public static readonly BindableProperty ValueProperty = BindableProperty.Create(
            nameof(Value), typeof(string), typeof(MeterRow), null,
            propertyChanged: (b, _, n) => ((MeterRow)b)._value.Text = (string?)n);

        /// <summary>Text after the value, e.g. "/ 140 g" or "of 27 days".</summary>
        public static readonly BindableProperty TargetProperty = BindableProperty.Create(
            nameof(Target), typeof(string), typeof(MeterRow), null,
            propertyChanged: (b, _, n) => ((MeterRow)b)._target.Text = string.IsNullOrEmpty((string?)n) ? null : " " + n);

        public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
            nameof(Progress), typeof(double), typeof(MeterRow), 0.0,
            propertyChanged: (b, _, n) => ((MeterRow)b)._meter.Progress = (double)n);

        public static readonly BindableProperty FillColorProperty = BindableProperty.Create(
            nameof(FillColor), typeof(Color), typeof(MeterRow), Colors.Green,
            propertyChanged: (b, _, n) => ((MeterRow)b)._meter.FillColor = (Color)n);

        public static readonly BindableProperty MeterHeightProperty = BindableProperty.Create(
            nameof(MeterHeight), typeof(double), typeof(MeterRow), 8.0,
            propertyChanged: (b, _, n) => ((MeterRow)b)._meter.HeightRequest = (double)n);

        public static readonly BindableProperty NoteProperty = BindableProperty.Create(
            nameof(Note), typeof(string), typeof(MeterRow), null,
            propertyChanged: (b, _, n) =>
            {
                var row = (MeterRow)b;
                row._note.Text = (string?)n;
                row._note.IsVisible = !string.IsNullOrEmpty((string?)n);
            });

        private readonly Label _title = new() { FontSize = 13 };
        private readonly Span _value = new() { FontFamily = "InterSemiBold" };
        private readonly Span _target = new();
        private readonly Meter _meter = new() { HeightRequest = 8 };
        private readonly Label _note = new() { FontSize = 12, IsVisible = false };

        public MeterRow()
        {
            _value.SetDynamicResource(Span.TextColorProperty, ThemeKeys.Ink);
            _target.SetDynamicResource(Span.TextColorProperty, ThemeKeys.Muted);
            _note.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Muted);
            _meter.SetDynamicResource(Meter.TrackColorProperty, ThemeKeys.Track);

            var values = new Label
            {
                FontSize = 13,
                HorizontalOptions = LayoutOptions.End,
                FormattedText = new FormattedString { Spans = { _value, _target } }
            };

            var header = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
            header.Add(_title, 0);
            header.Add(values, 1);

            Content = new VerticalStackLayout { Spacing = 6, Children = { header, _meter, _note } };
        }

        public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public string? Target { get => (string?)GetValue(TargetProperty); set => SetValue(TargetProperty, value); }
        public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
        public Color FillColor { get => (Color)GetValue(FillColorProperty); set => SetValue(FillColorProperty, value); }
        public double MeterHeight { get => (double)GetValue(MeterHeightProperty); set => SetValue(MeterHeightProperty, value); }
        public string? Note { get => (string?)GetValue(NoteProperty); set => SetValue(NoteProperty, value); }
    }
}
