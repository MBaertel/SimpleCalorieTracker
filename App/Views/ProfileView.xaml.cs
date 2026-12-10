using App.ViewModels;

namespace App.Views;

public partial class ProfileView : ContentView
{
    public ProfileView(ProfileViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
