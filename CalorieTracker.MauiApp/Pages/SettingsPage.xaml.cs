using CalorieTracker.Application.Navigation;
using CalorieTracker.MauiApp.Services;

namespace App.Pages;

public partial class SettingsPage : ContentView, ITabPage
{
    public PageInformation Info => new PageInformation("Settings", "settings.svg", 3);

    public SettingsPage()
	{
		InitializeComponent();
	}

    private void Picker_SelectedIndexChanged(object sender, EventArgs e)
    {
        var picker = (Picker)sender;
        var selected = picker.SelectedItem?.ToString();

        ThemeService.SetTheme(selected);
    }
}