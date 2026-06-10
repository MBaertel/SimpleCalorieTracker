using CalorieTracker.Application.Navigation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Types.Actions
{
    internal class AddIntakeAction : IAction
    {
        public string Title => "Track Calorie Intake";
        public string Route => "AddIntakeEntryPage";
        public string? Icon => "chef_hat.svg";
    }
}
