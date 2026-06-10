using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;

namespace App.Pages;

public partial class StatsPage : ContentView, ITabPage
{
	private readonly StatsPageViewModel _viewModel;

	public PageInformation Info { get; } = new PageInformation("Stats", "chart_1.svg",1);

    public StatsPage(StatsPageViewModel vm)
	{
		_viewModel = vm;

		InitializeComponent();
		BindingContext = _viewModel;
	}
}