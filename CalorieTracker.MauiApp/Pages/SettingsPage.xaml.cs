using CalorieTracker.Application.Navigation;

namespace App.Pages;

public partial class SettingsPage : ContentView, ITabPage
{
    public PageInformation Info => new PageInformation("Settings", "settings.svg", 3);

    public SettingsPage()
	{
		InitializeComponent();
	}
}