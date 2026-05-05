namespace App
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        public IServiceProvider Services => _serviceProvider;

        public App(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var appFrame = _serviceProvider.GetRequiredService<AppFramePage>();
            return new Window(appFrame);
        }
    }
}