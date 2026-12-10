using App.Theming;

namespace App.Controls
{
    /// <summary>Back button, title and subtitle at the top of a pushed page.</summary>
    public class PageHeader : ContentView
    {
        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(PageHeader), string.Empty,
            propertyChanged: (b, _, n) => ((PageHeader)b)._title.Text = (string)n);

        public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
            nameof(Subtitle), typeof(string), typeof(PageHeader), null,
            propertyChanged: (b, _, n) =>
            {
                var header = (PageHeader)b;
                header._subtitle.Text = (string?)n;
                header._subtitle.IsVisible = !string.IsNullOrEmpty((string?)n);
            });

        private readonly Label _title = new() { FontFamily = "InterBold", FontSize = 18 };
        private readonly Label _subtitle = new() { FontSize = 12, IsVisible = false };

        public PageHeader()
        {
            _title.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Ink);
            _subtitle.SetDynamicResource(Label.TextColorProperty, ThemeKeys.Muted);

            var back = new IconButton
            {
                Icon = Icons.ChevronLeft,
                Command = new Command(async () =>
                {
                    if (FindPage() is { } page && page.Navigation.NavigationStack.Count > 1)
                        await page.Navigation.PopAsync();
                })
            };
            SemanticProperties.SetDescription(back, "Back");

            var titles = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { _title, _subtitle } };
            var grid = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
            grid.Add(back, 0);
            grid.Add(titles, 1);
            Content = grid;
        }

        public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public string? Subtitle { get => (string?)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }

        private Page? FindPage()
        {
            Element? element = this;
            while (element != null && element is not Page) element = element.Parent;
            return element as Page;
        }
    }
}
