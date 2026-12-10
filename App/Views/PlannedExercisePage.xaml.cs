using App.ViewModels;

namespace App.Views;

public partial class PlannedExercisePage : ActivatingPage
{
    public PlannedExercisePage(PlannedExerciseEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
