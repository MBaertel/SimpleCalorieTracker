using CalorieTracker.Application.Common;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;

namespace CalorieTracker.MauiApp.Pages;

public partial class AddExcersizeEntryPage : ContentPage
{
	public ExcersizeEntryPageViewModel ViewModel { get; }

	public AddExcersizeEntryPage()
	{
		var trackingService = App.App.Services.GetRequiredService<ITrackingService>();

		ViewModel = new ExcersizeEntryPageViewModel(trackingService)
		{
			Title = string.Empty,
			Note = string.Empty,
			CaloriesBurned = 0
		};

		InitializeComponent();

		BindingContext = ViewModel;
	}

    private void Button_Clicked(object sender, EventArgs e)
    {
		Shell.Current.GoToAsync("..");
    }
}