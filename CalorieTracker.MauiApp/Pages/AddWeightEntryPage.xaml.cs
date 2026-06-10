using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;

namespace CalorieTracker.MauiApp.Pages;

public partial class AddWeightEntryPage : ContentPage
{
    public WeightEntryViewModel ViewModel { get; }

    public AddWeightEntryPage()
    {
        var trackingService = App.App.Services.GetRequiredService<ITrackingService>();

        ViewModel = new WeightEntryViewModel(trackingService)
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