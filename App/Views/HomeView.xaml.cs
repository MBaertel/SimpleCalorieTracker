using App.ViewModels;

namespace App.Views;

public partial class HomeView : ContentView
{
    public HomeView(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
