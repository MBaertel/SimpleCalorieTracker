using CalorieTracker.MauiApp.Overlays;
using CalorieTracker.MauiApp.Pages;
using Microsoft.Maui.Controls;

namespace CalorieTracker.MauiApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		Routing.RegisterRoute("AddExcersizeEntryPage", typeof(AddExcersizeEntryPage));
		Routing.RegisterRoute("AddWeightEntryPage", typeof(AddWeightEntryPage));
		Routing.RegisterRoute("AddIntakeEntryPage", typeof(AddIntakeEntryPage));

		Routing.RegisterRoute("ConfigureSchedulePage", typeof(ConfigureSchedulePage));
		Routing.RegisterRoute("SelectConsumablePage", typeof(SelectConsumablePage));
	}
}