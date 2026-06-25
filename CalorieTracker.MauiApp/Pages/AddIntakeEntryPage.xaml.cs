using CalorieTracker.Application.Common;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;

namespace CalorieTracker.MauiApp.Pages;

public partial class AddIntakeEntryPage : ContentPage
{
    public IntakeEntryPageViewModel ViewModel { get; }

    public AddIntakeEntryPage()
    {
        var trackingService = App.App.Services.GetRequiredService<ITrackingService>();
        var eventBus = App.App.Services.GetRequiredService<IEventBus>();

        ViewModel = new IntakeEntryPageViewModel(trackingService,eventBus);

        InitializeComponent();
        BindingContext = ViewModel;
    }

    private void SelectButton_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("SelectConsumablePage");
    }

    private void SaveButton_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..");
    }
}