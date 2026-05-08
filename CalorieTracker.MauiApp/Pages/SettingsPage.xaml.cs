using CalorieTracker.Application.Navigation;

namespace App.Pages;

public partial class SettingsPage : ContentView, ITabPage
{
    public NavTab TabInformation { get; } = new NavTab("Settings", "Settings", "settings.png", 3);
    public void Register() => Routing.RegisterRoute(TabInformation.Route, typeof(FoodPage));
    public SettingsPage()
	{
		InitializeComponent();
	}
}