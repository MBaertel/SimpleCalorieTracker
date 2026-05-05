using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Navigation
{
    public class NavigationService : INavigationService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly Stack<string> _history = new();

        private string _currentRoute;
        private object _currentView;

        public event EventHandler<NavigationChangedEventArgs> Navigated;

        public NavigationService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task NavigateAsync(string route)
        {
            if (string.IsNullOrWhiteSpace(route))
                return;

            if (!string.IsNullOrEmpty(_currentRoute))
                _history.Push(_currentRoute);

            _currentRoute = route;

            var view = ResolveView(route);
            _currentView = view;

            RaiseNavigated();

            await Task.CompletedTask;
        }

        public string GetCurrentRoute() => _currentRoute;
        public object GetCurrentView() => _currentView;

        private object ResolveView(string route)
        {
            var element = Routing.GetOrCreateContent(route,_serviceProvider);

            if (element == null)
                throw new InvalidOperationException($"No view registered for route {route}");

            return element;
        }


        private void RaiseNavigated()
        {
            Navigated?.Invoke(this,
                new NavigationChangedEventArgs(_currentRoute, _currentView));
        }
    }
}
