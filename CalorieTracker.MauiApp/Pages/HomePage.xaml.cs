using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;

namespace App.Pages;

public partial class HomePage : ContentView, ITabPage
{
    private readonly HomePageViewModel _viewModel;
    
    public NavTab TabInformation { get; } = new NavTab("Home", "Home", "home.svg",0);
    public void Register() => Routing.RegisterRoute(TabInformation.Route, typeof(HomePage));

    public HomePage(HomePageViewModel vm)
    {
        _viewModel = vm;

        InitializeComponent();
        BindingContext = _viewModel;
    }
}
