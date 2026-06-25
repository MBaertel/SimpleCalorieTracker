using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;

namespace CalorieTracker.MauiApp.Pages;

public partial class AddWeightEntryPage : ContentPage
{
    public WeightEntryPageViewModel ViewModel { get; }

    public AddWeightEntryPage()
    {
        var trackingService = App.App.Services.GetRequiredService<ITrackingService>();

        ViewModel = new WeightEntryPageViewModel(trackingService)
        {
            Weight = 0,
            Note = string.Empty,
            Date = DateTime.Today,
            TimeOfDay = DateTime.Now.TimeOfDay
        };
        BindingContext = ViewModel;
        InitializeComponent();
    }

    private void Button_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..");
    }
}