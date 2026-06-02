using CalorieTracker.Application.Navigation;

namespace App.Pages;

public partial class FoodPage : ContentView, ITabPage
{
    public NavTab TabInformation { get; } = new NavTab("Food", "Food", "chef_hat.svg", 2);
    public void Register() => Routing.RegisterRoute(TabInformation.Route, typeof(FoodPage));
    
    public FoodPage()
	{
		InitializeComponent();
	}
}