using Microsoft.Maui.Handlers;

namespace App.Handlers
{
    /// <summary>
    /// Removes the platform's own Entry chrome (underline / border / focus background):
    /// entries are always placed inside a themed Border in this app.
    /// </summary>
    internal static class BorderlessEntry
    {
        public static void Register()
        {
            EntryHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
            {
#if ANDROID
                handler.PlatformView.Background = null;
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
                var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
                var textBox = handler.PlatformView;
                textBox.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                foreach (var key in new[]
                {
                    "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused",
                    "TextControlBorderBrush", "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused"
                })
                {
                    textBox.Resources[key] = transparent;
                }
#endif
            });
        }
    }
}
