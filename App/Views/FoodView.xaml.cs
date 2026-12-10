using App.ViewModels;

namespace App.Views;

public partial class FoodView : ContentView
{
    public FoodView(FoodViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
