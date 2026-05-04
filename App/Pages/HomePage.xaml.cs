using App.ViewModels;

namespace App.Pages;

public partial class HomePage : ContentPage
{
    private readonly HomePageViewModel _viewModel;

    public HomePage(HomePageViewModel vm)
    {
        _viewModel = vm;

        InitializeComponent();
        BindingContext = _viewModel;
    }
}
