using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Navigation
{
    public interface IRoutedPage
    {
        public string Route { get; }
        public string? Title { get; }
    }
}
