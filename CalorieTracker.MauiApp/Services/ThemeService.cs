using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Services
{
    public class ThemeService
    {
        public static void SetTheme(string themeName)
        {
            var merged = App.App.Current.Resources.MergedDictionaries;

            var currentTheme = merged.LastOrDefault();
            if (currentTheme != null)
                merged.Remove(currentTheme);

            ResourceDictionary newTheme = themeName switch
            {
                "Light" => new ResourceDictionary
                {
                    Source = new Uri("Resources/Styles/Themes/Light.xaml", UriKind.Relative)
                },
                "Dark" => new ResourceDictionary
                {
                    Source = new Uri("Resources/Styles/Themes/Light.xaml", UriKind.Relative)
                },
                "Schland" => new ResourceDictionary
                {
                    Source = new Uri("Resources/Styles/Themes/Schland.xaml", UriKind.Relative)
                },
                _ => new ResourceDictionary
                {
                    Source = new Uri("Resources/Styles/Themes/Default.xaml", UriKind.Relative)
                },

            };

            merged.Add(newTheme);
        }
    }
}
