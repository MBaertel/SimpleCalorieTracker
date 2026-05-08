using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CalorieTracker.Application.Navigation
{
    public class NavTab
    {
        public string Title { get; set; }
        public string Route { get; set; }
        public string Icon { get; set; }
        public int? Order { get; set; }

        public NavTab(string title, string route, string icon,int? order = null)
        {
            Title = title;
            Route = route;
            Icon = icon;
            Order = order;
        }
    }
}
