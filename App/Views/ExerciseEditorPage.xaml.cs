using App.ViewModels;

namespace App.Views;

public partial class ExerciseEditorPage : ActivatingPage
{
    public ExerciseEditorPage(ExerciseEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
