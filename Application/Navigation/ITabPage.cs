using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Navigation
{
    public interface ITabPage
    {
        NavTab TabInformation { get; }
        void Register();
    }
}
