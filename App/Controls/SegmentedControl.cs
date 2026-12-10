using App.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace App.Controls
{
    public enum SegmentedAppearance
    {
        /// <summary>Equal-width segments inside one rounded container.</summary>
        Segmented,
        /// <summary>Separate pill chips sized to their text.</summary>
        Chips
    }

    /// <summary>
    /// Single-choice selector. The selected item is drawn in Ink with Bg text, the rest muted.
    /// All colours are theme keys, so the control follows theme swaps.
    /// </summary>
    public class SegmentedControl : ContentView
    {
        public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
            nameof(Items), typeof(IList<string>), typeof(SegmentedControl), null,
            propertyChanged: (b, _, _) => ((SegmentedControl)b).Build());

        public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
            nameof(SelectedIndex), typeof(int), typeof(SegmentedControl), 0, BindingMode.TwoWay,
            propertyChanged: (b, _, _) => ((SegmentedControl)b).UpdateSelection());

        public static readonly BindableProperty AppearanceProperty = BindableProperty.Create(
            nameof(Appearance), typeof(SegmentedAppearance), typeof(SegmentedControl), SegmentedAppearance.Segmented,
            propertyChanged: (b, _, _) => ((SegmentedControl)b).Build());

        private readonly List<(Border Cell, Label Text)> _cells = new();

        public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
        public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
        public SegmentedAppearance Appearance { get => (SegmentedAppearance)GetValue(AppearanceProperty); set => SetValue(AppearanceProperty, value); }

        private void Build()
        {
            _cells.Clear();
            var items = Items ?? Array.Empty<string>();
            var chips = Appearance == SegmentedAppearance.Chips;

            Layout host;
            if (chips)
            {
                host = new HorizontalStackLayout { Spacing = 8 };
            }
            else
            {
                var grid = new Grid { ColumnSpacing = 4 };
                foreach (var _ in items)
                    grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                host = grid;
            }

            for (var i = 0; i < items.Count; i++)
            {
                var index = i;
                var label = new Label
                {
                    Text = items[i],
                    FontSize = 13,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                };
                var cell = new Border
                {
                    HeightRequest = 36,
                    Padding = chips ? new Thickness(14, 0) : 0,
                    StrokeThickness = chips ? 1 : 0,
                    StrokeShape = new RoundRectangle { CornerRadius = chips ? 18 : 10 },
                    Content = label
                };
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => SelectedIndex = index;
                cell.GestureRecognizers.Add(tap);

                if (host is Grid g) g.Add(cell, i);
                else host.Add(cell);
                _cells.Add((cell, label));
            }

            if (chips)
            {
                Content = host;
            }
            else
            {
                var container = new Border
                {
                    Padding = 4,
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = host
                };
                container.SetDynamicResource(BackgroundColorProperty, ThemeKeys.Surface);
                container.SetDynamicResource(Border.StrokeProperty, ThemeKeys.Line + ThemeKeys.BrushSuffix);
                Content = container;
            }

            UpdateSelection();
        }

        private void UpdateSelection()
        {
            var chips = Appearance == SegmentedAppearance.Chips;
            for (var i = 0; i < _cells.Count; i++)
            {
                var (cell, label) = _cells[i];
                var selected = i == SelectedIndex;

                if (selected)
                {
                    // A local value outranks a dynamic resource, so drop the unselected state's Transparent first.
                    cell.ClearValue(BackgroundColorProperty);
                    cell.ClearValue(Border.StrokeProperty);
                    cell.SetDynamicResource(BackgroundColorProperty, ThemeKeys.Ink);
                    cell.SetDynamicResource(Border.StrokeProperty, ThemeKeys.Ink + ThemeKeys.BrushSuffix);
                    label.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Bg);
                    label.FontFamily = "InterSemiBold";
                }
                else
                {
                    if (chips)
                    {
                        cell.SetDynamicResource(BackgroundColorProperty, ThemeKeys.Surface);
                        cell.SetDynamicResource(Border.StrokeProperty, ThemeKeys.Line + ThemeKeys.BrushSuffix);
                        label.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Ink);
                    }
                    else
                    {
                        cell.BackgroundColor = Colors.Transparent;
                        cell.Stroke = Colors.Transparent;
                        label.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Muted);
                    }
                    label.FontFamily = "InterMedium";
                }
            }
        }
    }
}
