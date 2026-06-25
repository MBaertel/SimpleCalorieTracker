using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.ViewModels;
using Microsoft.Maui.Controls;

namespace CalorieTracker.MauiApp.Overlays;

public partial class ActionMenuOverlay : ContentView
{
    public ActionMenuViewModel ViewModel { get; }

    public event EventHandler Closed;

    public static BindableProperty BackgroundColorProperty =
        BindableProperty.Create(
            nameof(BackgroundColor),
            typeof(Color),
            typeof(ActionMenuOverlay),
            Colors.White);
    public Color BackgroundColor
    {
        get => (Color)GetValue(BackgroundColorProperty);
        set => SetValue(BackgroundColorProperty,value);
    } 

    public ActionMenuOverlay(ActionMenuViewModel viewModel)
	{
        ViewModel = viewModel;
		InitializeComponent();

        BindingContext = ViewModel;
	}

    private void CollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if(e.CurrentSelection.Count > 0 && e.CurrentSelection.First() is IAction action)
        {
            Shell.Current.GoToAsync(action.Route);
            Collection.SelectedItem = null;
            Closed?.Invoke(this, e);
        }
    }

    private void TapGestureRecognizer_Tapped(object sender, TappedEventArgs e)
    {
        Closed?.Invoke(this, e);
    }
}