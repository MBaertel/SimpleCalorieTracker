using CalorieTracker.Application.Navigation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Types.Actions
{
    internal class AddExcersizeAction : IAction
    {
        public string Title => "Add Excersize Entry";
        public string Route => "AddExcersizeEntryPage";
        public string? Icon => "chart_1.svg";
    }
}
