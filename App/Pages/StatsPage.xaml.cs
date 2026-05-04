using App.ViewModels;

namespace App.Pages;

public partial class StatsPage : ContentPage
{
	private StatsPageViewModel _viewModel;

	public StatsPage(StatsPageViewModel vm)
	{
		_viewModel = vm;

		InitializeComponent();
		BindingContext = _viewModel;
	}
}