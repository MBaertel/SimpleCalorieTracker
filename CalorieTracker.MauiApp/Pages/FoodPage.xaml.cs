using CalorieTracker.Application.Navigation;
using Microsoft.Maui.Controls;

namespace App.Pages;

public partial class FoodPage : ContentView, ITabPage
{
    public PageInformation Info => new PageInformation("Food", "chef_hat.svg", 2);
    
    public FoodPage()
	{
		InitializeComponent();
	}
}