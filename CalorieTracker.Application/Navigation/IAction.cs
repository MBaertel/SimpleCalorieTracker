using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Navigation
{
    public interface IAction
    {
        public string Title { get; }
        public string Route { get; }
        public string? Icon { get; }
    }
}
