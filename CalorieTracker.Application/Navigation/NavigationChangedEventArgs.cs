using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CalorieTracker.Application.Navigation
{
    public class NavigationChangedEventArgs : EventArgs
    {
        public string Route { get; }
        public object View { get; }

        public NavigationChangedEventArgs(string route, object view)
        {
            Route = route;
            View = view;
        }
    }
}
