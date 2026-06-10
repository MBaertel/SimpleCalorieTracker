using CalorieTracker.Application.Navigation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Types.Actions
{
    internal class AddWeightAction : IAction
    {
        public string Title => "Add Weight Entry";
        public string Route => "AddWeightEntryPage";
        public string? Icon => "add_circle.svg";
    }
}
