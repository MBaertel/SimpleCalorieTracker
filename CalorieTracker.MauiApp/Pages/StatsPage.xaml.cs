using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;

namespace App.Pages;

public partial class StatsPage : ContentView, ITabPage
{
	private readonly StatsPageViewModel _viewModel;

	public NavTab TabInformation { get; } = new NavTab("Stats", "Stats", "chart_1.svg",1);
    public void Register() => Routing.RegisterRoute(TabInformation.Route, typeof(StatsPage));

    public StatsPage(StatsPageViewModel vm)
	{
		_viewModel = vm;

		InitializeComponent();
		BindingContext = _viewModel;
	}
}