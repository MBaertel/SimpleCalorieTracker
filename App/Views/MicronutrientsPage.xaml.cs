using App.ViewModels;

namespace App.Views;

public partial class MicronutrientsPage : ActivatingPage
{
    public MicronutrientsPage(MicronutrientsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
