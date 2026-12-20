namespace App.Navigation
{
    /// <summary>Which page shows which view model; filled in by <see cref="PageRegistrations.AddPage{TPage, TViewModel}"/>.</summary>
    public sealed class PageRegistry
    {
        private readonly Dictionary<Type, Type> _pages = new();

        public void Map(Type viewModel, Type page) => _pages[viewModel] = page;

        public Type PageFor(Type viewModel) =>
            _pages.TryGetValue(viewModel, out var page)
                ? page
                : throw new InvalidOperationException($"No page is registered for {viewModel.Name}.");
    }

    public static class PageRegistrations
    {
        /// <summary>Registers a pushed page and its view model (both transient) and maps one to the other.</summary>
        public static IServiceCollection AddPage<TPage, TViewModel>(this IServiceCollection services)
            where TPage : Page where TViewModel : class
        {
            services.AddTransient<TViewModel>();
            services.AddTransient<TPage>();
            Registry(services).Map(typeof(TViewModel), typeof(TPage));
            return services;
        }

        private static PageRegistry Registry(IServiceCollection services)
        {
            var existing = services.FirstOrDefault(x => x.ServiceType == typeof(PageRegistry))?.ImplementationInstance as PageRegistry;
            if (existing != null) return existing;
            var registry = new PageRegistry();
            services.AddSingleton(registry);
            return registry;
        }
    }

    public sealed class NavigationService : INavigationService
    {
        private readonly IServiceProvider _services;
        private readonly PageRegistry _pages;

        public NavigationService(IServiceProvider services, PageRegistry pages)
        {
            _services = services;
            _pages = pages;
        }

        public Task PushAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class
        {
            var page = (Page)_services.GetRequiredService(_pages.PageFor(typeof(TViewModel)));
            var viewModel = page.BindingContext as TViewModel
                ?? throw new InvalidOperationException($"{page.GetType().Name} isn't bound to a {typeof(TViewModel).Name}.");
            configure?.Invoke(viewModel);
            return Navigation.PushAsync(page);
        }

        public Task PopAsync() => Navigation.PopAsync();

        public Task ShowPopupAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class
        {
            var page = (Page)_services.GetRequiredService(_pages.PageFor(typeof(TViewModel)));
            var viewModel = page.BindingContext as TViewModel
                ?? throw new InvalidOperationException($"{page.GetType().Name} isn't bound to a {typeof(TViewModel).Name}.");
            configure?.Invoke(viewModel);
            // No slide-in: the popup page fades its own card in over a see-through background.
            return Navigation.PushModalAsync(page, animated: false);
        }

        public async Task ClosePopupAsync()
        {
            if (Navigation.ModalStack.Count > 0) await Navigation.PopModalAsync(animated: false);
        }

        private static INavigation Navigation =>
            Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation
            ?? throw new InvalidOperationException("No window is open.");
    }
}
