using App.ViewModels;

namespace App
{
    public partial class MainPage : ContentPage
    {
        private readonly MainPageViewModel _viewModel;

        public MainPage(MainPageViewModel vm)
        {
            _viewModel = vm;

            InitializeComponent();
            BindingContext = _viewModel;
        }
    }
}
