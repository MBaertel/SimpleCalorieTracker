using ApplicationLibrary.Navigation;
using ApplicationServices.Utils;
using Microsoft.Maui.Controls;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace App;

public partial class AppFramePage : ContentPage
{
	private readonly INavigationService _navigationService;
	private readonly Dictionary<string, NavTab> _tabsByRoute = new();
    public ObservableCollection<NavTab> Tabs { get; set; } = new();
    public NavTab? SelectedTab { get; set; }

	public AppFramePage(INavigationService navigationService,IEnumerable<ITabPage> tabs)
	{
		_navigationService = navigationService;
        
		_navigationService.Navigated += RouteChanged;
		Tabs.CollectionChanged += OnTabsChanged;

        var tabInformation = tabs.Select(x => x.TabInformation)
			.OrderBy(x => x.Order);
		Tabs.AddRange(tabInformation);

		InitializeComponent();

		if(Tabs.Any())
		{
			var first = Tabs.Skip(1).First();
			_ = _navigationService.NavigateAsync(first.Route);
		}
	}

    private void OnTabsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
		_tabsByRoute.Clear();
        foreach (var tab in Tabs)
        {
			_tabsByRoute[tab.Route] = tab;
        }
    }

    private async void OnTabInvoked(object sender,NavTab e)
	{
		await _navigationService.NavigateAsync(e.Route);
	}

	private async void RouteChanged(object? sender, NavigationChangedEventArgs e)
	{
		if (!_tabsByRoute.ContainsKey(e.Route)) return;
		SelectedTab = _tabsByRoute[e.Route];
		ShellHost.Content = (View)e.View;
	}
}