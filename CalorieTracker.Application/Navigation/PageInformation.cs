using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Navigation
{
    public class PageInformation
    {
        public string Title { get; set; }
        public string Icon { get; set; }
        public int? Order { get; set; }

        public PageInformation(string title, string icon, int? order = null)
        {
            Title = title; 
            Icon = icon; 
            Order = order;
        }
    }
}
