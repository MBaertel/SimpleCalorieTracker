namespace App.Navigation
{
    /// <summary>
    /// Full-screen page navigation (pushed on top of the tabbed main page).
    /// Tab switching and the Add sheet are owned by <see cref="ViewModels.MainViewModel"/>.
    /// </summary>
    public interface INavigationService
    {
        Task PushAsync<TPage>() where TPage : Page;

        /// <summary>Pushes a page after passing parameters to its view model (its BindingContext).</summary>
        Task PushAsync<TPage, TViewModel>(Action<TViewModel> configure) where TPage : Page where TViewModel : class;

        Task PopAsync();
    }
}
