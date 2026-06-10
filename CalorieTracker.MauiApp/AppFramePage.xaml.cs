using Microsoft.Maui.Controls;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CalorieTracker.Application.Utils;
using CalorieTracker.Application.Navigation;
using System.ComponentModel;
using CalorieTracker.Application.ViewModels;
using CalorieTracker.MauiApp.Overlays;

namespace App;

public partial class AppFramePage : ContentPage, INotifyPropertyChanged
{
    public ObservableCollection<ITabPage> Tabs { get; } = new();

	private ITabPage selectedTab;
    public ITabPage SelectedTab
	{
		get => selectedTab;
		set
		{
			if(value != selectedTab)
			{
				selectedTab = value;
				OnPropertyChanged();
			}
		}
	}

	public AppFramePage(IEnumerable<ITabPage> tabs,ActionMenuViewModel actionMenuVm)
	{

		tabs = tabs.OrderBy(x => x.Info.Order);
		Tabs.AddRange(tabs);

		InitializeComponent();

		var actionOverlay = new ActionMenuOverlay(actionMenuVm);
		Overlay.Content = actionOverlay;
		actionOverlay.Closed += OnActionMenuClosed;
    }

	private async void OnActionButtonClicked(object? sender,EventArgs e)
	{
		Overlay.IsVisible = !Overlay.IsVisible;
	}

	private async void OnActionMenuClosed(object? sender,EventArgs e)
	{
		Overlay.IsVisible = false;
	}
}