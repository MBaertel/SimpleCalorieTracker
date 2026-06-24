using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;

namespace App.Pages;

public partial class HomePage : ContentView, ITabPage
{
    private readonly HomePageViewModel _viewModel;

    public PageInformation Info => new PageInformation("Home", "home.svg", 0);

    public HomePage(HomePageViewModel vm)
    {
        _viewModel = vm;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    private void SvgImageButton_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("ConfigureSchedulePage");
    }
}
