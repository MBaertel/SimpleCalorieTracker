using App.Navigation;
using System.ComponentModel;
using System.Diagnostics;

namespace App.Views;

public partial class MainPage : ContentPage
{
    private static readonly IReadOnlyDictionary<AppTab, Type> TabViews = new Dictionary<AppTab, Type>
    {
        [AppTab.Home] = typeof(HomeView),
        [AppTab.Stats] = typeof(StatsView),
        [AppTab.Food] = typeof(FoodView),
        [AppTab.Profile] = typeof(ProfileView),
    };

    private readonly MainViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly Onboarding _onboarding;
    private readonly Dictionary<AppTab, View> _views = new();

    public MainPage(MainViewModel viewModel, AddSheetViewModel addSheet, Onboarding onboarding, IServiceProvider services)
    {
        _viewModel = viewModel;
        _services = services;
        _onboarding = onboarding;

        InitializeComponent();
        BindingContext = viewModel;
        Sheet.BindingContext = addSheet;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ShowTab(viewModel.SelectedTab);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Returning from a pushed page (e.g. food search) may have changed what the tab shows.
        Activate(TabHost.Content?.BindingContext);
        // After this page is up, so the builder is pushed on top of it (and Back or Skip lands here).
        Dispatcher.Dispatch(ShowPlanBuilderIfNew);
    }

    private async void ShowPlanBuilderIfNew()
    {
        try
        {
            await _onboarding.ShowPlanBuilderIfNewAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Opening the plan builder failed: {ex}");
        }
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.SelectedTab):
                ShowTab(_viewModel.SelectedTab);
                break;
            case nameof(MainViewModel.IsAddSheetOpen):
                await AnimateSheetAsync(_viewModel.IsAddSheetOpen);
                break;
        }
    }

    private void ShowTab(AppTab tab)
    {
        if (!_views.TryGetValue(tab, out var view))
        {
            view = (View)_services.GetRequiredService(TabViews[tab]);
            _views[tab] = view;
        }

        TabHost.Content = view;
        Activate(view.BindingContext);
    }

    private async Task AnimateSheetAsync(bool open)
    {
        var offscreen = Sheet.Height > 0 ? Sheet.Height : Height;

        if (open)
        {
            Sheet.TranslationY = offscreen;
            SheetLayer.IsVisible = true;
            Activate(Sheet.BindingContext);
            await Task.WhenAll(
                Scrim.FadeToAsync(1, 180),
                Sheet.TranslateToAsync(0, 0, 240, Easing.CubicOut));
        }
        else
        {
            await Task.WhenAll(
                Scrim.FadeToAsync(0, 150),
                Sheet.TranslateToAsync(0, offscreen, 200, Easing.CubicIn));
            // The sheet may have been reopened while closing.
            if (!_viewModel.IsAddSheetOpen)
                SheetLayer.IsVisible = false;
        }
    }

    private static async void Activate(object? viewModel)
    {
        if (viewModel is not IActivatable activatable) return;

        try
        {
            await activatable.ActivateAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Activation failed for {viewModel.GetType().Name}: {ex}");
        }
    }
}
