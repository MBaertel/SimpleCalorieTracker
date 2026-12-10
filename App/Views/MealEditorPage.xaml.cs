using App.ViewModels;

namespace App.Views;

public partial class MealEditorPage : ActivatingPage
{
    public MealEditorPage(MealEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
