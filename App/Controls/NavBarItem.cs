using App.Theming;
using System.Windows.Input;

namespace App.Controls
{
    /// <summary>Bottom bar tab: icon over label, Accent when selected, Muted otherwise.</summary>
    public class NavBarItem : ContentView
    {
        public static readonly BindableProperty IconProperty = BindableProperty.Create(
            nameof(Icon), typeof(string), typeof(NavBarItem), null,
            propertyChanged: (b, _, n) => ((NavBarItem)b)._icon.Data = (string?)n);

        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(NavBarItem), null,
            propertyChanged: (b, _, n) => ((NavBarItem)b)._title.Text = (string?)n);

        public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(
            nameof(IsSelected), typeof(bool), typeof(NavBarItem), false,
            propertyChanged: (b, _, _) => ((NavBarItem)b).UpdateState());

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(NavBarItem));

        public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
            nameof(CommandParameter), typeof(object), typeof(NavBarItem));

        private readonly IconView _icon = new() { HorizontalOptions = LayoutOptions.Center };
        private readonly Label _title = new() { FontSize = 11, HorizontalOptions = LayoutOptions.Center };

        public NavBarItem()
        {
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                MinimumHeightRequest = 48,
                VerticalOptions = LayoutOptions.Center,
                Children = { _icon, _title }
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (Command?.CanExecute(CommandParameter) == true)
                    Command.Execute(CommandParameter);
            };
            GestureRecognizers.Add(tap);
            UpdateState();
        }

        public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
        public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
        public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
        public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

        private void UpdateState()
        {
            var key = IsSelected ? ThemeKeys.Accent : ThemeKeys.Muted;
            _icon.SetDynamicResource(IconView.ColorProperty, key);
            _title.SetDynamicResource(Label.TextColorProperty, key);
            _title.FontFamily = IsSelected ? "InterSemiBold" : "InterMedium";
        }
    }
}
