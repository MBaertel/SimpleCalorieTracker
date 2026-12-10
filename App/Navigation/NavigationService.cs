namespace App.Navigation
{
    public sealed class NavigationService : INavigationService
    {
        private readonly IServiceProvider _services;

        public NavigationService(IServiceProvider services)
        {
            _services = services;
        }

        public Task PushAsync<TPage>() where TPage : Page =>
            Navigation.PushAsync(_services.GetRequiredService<TPage>());

        public Task PushAsync<TPage, TViewModel>(Action<TViewModel> configure) where TPage : Page where TViewModel : class
        {
            var page = _services.GetRequiredService<TPage>();
            configure(page.BindingContext as TViewModel
                ?? throw new InvalidOperationException($"{typeof(TPage).Name} isn't bound to a {typeof(TViewModel).Name}."));
            return Navigation.PushAsync(page);
        }

        public Task PopAsync() => Navigation.PopAsync();

        private static INavigation Navigation =>
            Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation
            ?? throw new InvalidOperationException("No window is open.");
    }
}
