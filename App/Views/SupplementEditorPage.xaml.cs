using App.ViewModels;

namespace App.Views;

public partial class SupplementEditorPage : ActivatingPage
{
    public SupplementEditorPage(SupplementEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
