using CalorieTracker.Application.Common;
using CalorieTracker.Application.Foods;
using CalorieTracker.Application.ViewModels;
using CalorieTracker.Domain.Repositories;

namespace CalorieTracker.MauiApp.Pages;

public partial class SelectConsumablePage : ContentPage
{
	private readonly SelectConsumablePageViewModel _viewModel;

	public SelectConsumablePage()
	{
		var foodService = App.App.Services.GetRequiredService<IFoodService>();
		var consumables = App.App.Services.GetRequiredService<IConsumableRepository>();
		var eventBus = App.App.Services.GetRequiredService<IEventBus>();


		_viewModel = new SelectConsumablePageViewModel(foodService, consumables, eventBus);

		InitializeComponent();
		BindingContext = _viewModel;
	}

    private void SvgImageButton_Clicked(object sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..");
    }
}