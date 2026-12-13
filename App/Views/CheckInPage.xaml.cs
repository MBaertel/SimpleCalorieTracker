using Presentation.ViewModels;

namespace App.Views;

public partial class CheckInPage : ActivatingPage
{
    public CheckInPage(CheckInViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
