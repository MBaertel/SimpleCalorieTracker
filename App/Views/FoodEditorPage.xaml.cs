using App.ViewModels;

namespace App.Views;

public partial class FoodEditorPage : ActivatingPage
{
    public FoodEditorPage(FoodEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
