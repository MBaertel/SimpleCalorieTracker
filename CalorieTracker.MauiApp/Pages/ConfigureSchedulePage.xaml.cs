using CalorieTracker.Application.ViewModels;

namespace CalorieTracker.MauiApp.Pages;

public partial class ConfigureSchedulePage : ContentPage
{
	public ConfigureSchedulePageViewModel ViewModel { get; set; }

	public ConfigureSchedulePage(ConfigureSchedulePageViewModel viewModel)
	{
		ViewModel = viewModel;

		InitializeComponent();
        BindingContext = ViewModel;
    }

    private void Button_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..");
    }
}