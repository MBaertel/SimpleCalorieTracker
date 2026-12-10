using App.ViewModels;

namespace App.Views;

public partial class StatsView : ContentView
{
    public StatsView(StatsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
