namespace Presentation.Navigation
{
    /// <summary>
    /// Full-screen page navigation (pushed on top of the tabbed main page), addressed by view model:
    /// the app maps each view model to its page. Tab switching and the Add sheet are owned by
    /// <see cref="ViewModels.MainViewModel"/>.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>Pushes the page for <typeparamref name="TViewModel"/>, after passing parameters to its view model.</summary>
        Task PushAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class;

        Task PopAsync();

        /// <summary>Shows the page for <typeparamref name="TViewModel"/> as a popup over the current page.</summary>
        Task ShowPopupAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class;

        /// <summary>Closes the popup opened by <see cref="ShowPopupAsync{TViewModel}"/>.</summary>
        Task ClosePopupAsync();
    }
}
