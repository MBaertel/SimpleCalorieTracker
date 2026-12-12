namespace App.Views;

public partial class AmountPage : ActivatingPage
{
    public AmountPage(AmountViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
