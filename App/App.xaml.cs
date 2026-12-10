using App.Theming;
using App.Views;

namespace App
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services, IThemeService themes)
        {
            _services = services;
            InitializeComponent();
            themes.Initialize(this);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var root = new NavigationPage(_services.GetRequiredService<MainPage>());
            var window = new Window(root) { Title = "Simple Calorie Tracker" };
#if WINDOWS
            // Phone-sized window on desktop, matching the 390pt-wide design.
            window.Width = 420;
            window.Height = 900;
#endif
            return window;
        }
    }
}
