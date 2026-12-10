using Presentation.Navigation;
using Presentation.Utils;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>State of the main page: which tab is shown and whether the Add sheet is open.</summary>
    public sealed class MainViewModel : ViewModelBase
    {
        private AppTab _selectedTab = AppTab.Home;
        private bool _isAddSheetOpen;

        public MainViewModel()
        {
            SelectTabCommand = new RelayCommand(x => SelectTab((AppTab)x!));
            ToggleAddSheetCommand = new RelayCommand(() => IsAddSheetOpen = !IsAddSheetOpen);
            CloseAddSheetCommand = new RelayCommand(CloseAddSheet);
        }

        public AppTab SelectedTab
        {
            get => _selectedTab;
            private set => SetProperty(ref _selectedTab, value);
        }

        public bool IsAddSheetOpen
        {
            get => _isAddSheetOpen;
            private set => SetProperty(ref _isAddSheetOpen, value);
        }

        public ICommand SelectTabCommand { get; }
        public ICommand ToggleAddSheetCommand { get; }
        public ICommand CloseAddSheetCommand { get; }

        public void SelectTab(AppTab tab)
        {
            IsAddSheetOpen = false;
            SelectedTab = tab;
        }

        public void OpenAddSheet() => IsAddSheetOpen = true;

        public void CloseAddSheet() => IsAddSheetOpen = false;
    }
}
