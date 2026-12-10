using App.ViewModels;
using System.Diagnostics;

namespace App.Views
{
    /// <summary>A pushed page whose view model (re)loads each time the page appears.</summary>
    public class ActivatingPage : ContentPage
    {
        public ActivatingPage()
        {
            // The page draws its own back button (PageHeader); hide the platform one (title bar on Windows).
            NavigationPage.SetHasBackButton(this, false);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is not IActivatable activatable) return;

            try
            {
                await activatable.ActivateAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Activation failed for {BindingContext.GetType().Name}: {ex}");
            }
        }
    }
}
