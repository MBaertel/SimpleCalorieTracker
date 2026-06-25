using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;
using Microsoft.Maui.Controls;

namespace App.Pages;

public partial class FoodPage : ContentView, ITabPage
{
    private FoodPageViewModel _viewModel;
    public PageInformation Info => new PageInformation("Food", "chef_hat.svg", 2);
    
    public FoodPage(FoodPageViewModel vm)
	{
        _viewModel = vm;

        InitializeComponent();
        BindingContext = _viewModel;
    }
}