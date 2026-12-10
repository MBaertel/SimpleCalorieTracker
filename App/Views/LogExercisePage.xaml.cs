using App.ViewModels;

namespace App.Views;

public partial class LogExercisePage : ActivatingPage
{
    public LogExercisePage(LogExerciseViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
