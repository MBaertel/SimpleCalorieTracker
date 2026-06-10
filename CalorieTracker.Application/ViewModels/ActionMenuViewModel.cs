using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace CalorieTracker.Application.ViewModels
{
    public class ActionMenuViewModel : ViewModelBase
    {
        public ObservableCollection<IAction> Actions { get; } = new();

        public ActionMenuViewModel(IEnumerable<IAction> actions)
        {
            Actions.AddRange(actions);
        }
    }
}
