using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace App.Types
{
    public abstract class NavItem
    {
        public string Icon { get; set; }
    }

    public class NavFab : NavItem
    {
        public ICommand Command { get; set; }
    }

    public class NavTab : NavItem
    {
        public string Title { get; set; }
        public string Route { get; set; }
    }
}
