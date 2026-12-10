using App.ViewModels;

namespace App.Views;

public partial class PlanSetupPage : ActivatingPage
{
    public PlanSetupPage(PlanSetupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        // Each step starts at its top, not where the previous one was scrolled to.
        viewModel.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(PlanSetupViewModel.Step))
                await Scroller.ScrollToAsync(0, 0, false);
        };
    }
}
