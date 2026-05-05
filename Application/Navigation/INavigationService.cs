using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Navigation
{
    public interface INavigationService
    {
        event EventHandler<NavigationChangedEventArgs> Navigated;

        Task NavigateAsync(string route);

        string GetCurrentRoute();
        object GetCurrentView();
    }
}
