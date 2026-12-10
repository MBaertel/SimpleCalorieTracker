using App.ViewModels;

namespace App.Views;

public partial class FoodSearchPage : ContentPage
{
    private readonly FoodSearchViewModel _viewModel;

    public FoodSearchPage(FoodSearchViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.ActivateAsync();
        SearchEntry.Focus();
    }
}
