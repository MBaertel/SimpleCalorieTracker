using Presentation.ViewModels;

namespace App.Views;

public partial class LogSessionPage : ActivatingPage
{
    public LogSessionPage(LogSessionViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
