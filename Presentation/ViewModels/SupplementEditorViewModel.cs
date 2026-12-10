using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using ApplicationLibrary.Persistence.Supplements;
using Domain.Foods;
using Domain.Types;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    public sealed record SupplementNutrientRow(Micronutrient Nutrient, decimal Amount, string Name, string AmountText);

    public sealed class SupplementEditorViewModel : ViewModelBase
    {
        private readonly ISupplementRepository _supplements;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;

        private Supplement? _existing;
        private string _name = string.Empty, _doseLabel = string.Empty, _amount = string.Empty;
        private int _selectedNutrient = -1;
        private string? _error;

        public SupplementEditorViewModel(ISupplementRepository supplements, IDialogService dialogs, INavigationService navigation)
        {
            _supplements = supplements;
            _dialogs = dialogs;
            _navigation = navigation;

            AddNutrientCommand = new RelayCommand(AddNutrient);
            RemoveNutrientCommand = new RelayCommand(x => { Nutrients.Remove((SupplementNutrientRow)x!); OnPropertyChanged(nameof(HasNutrients)); });
            SaveCommand = new AsyncRelayCommand(SaveAsync);
            DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        }

        public string Title => _existing == null ? "Add supplement" : "Edit supplement";
        public bool IsExisting => _existing != null;

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string DoseLabel { get => _doseLabel; set => SetProperty(ref _doseLabel, value); }

        public IList<string> NutrientNames { get; } = Micronutrients.All.Select(x => x.Name).ToList();
        public int SelectedNutrient { get => _selectedNutrient; set { if (SetProperty(ref _selectedNutrient, value)) OnPropertyChanged(nameof(UnitText)); } }
        public string UnitText => SelectedNutrient >= 0 ? Micronutrients.All[SelectedNutrient].UnitSymbol : string.Empty;
        public string Amount { get => _amount; set => SetProperty(ref _amount, value); }

        public ObservableCollection<SupplementNutrientRow> Nutrients { get; } = new();
        public bool HasNutrients => Nutrients.Count > 0;

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand AddNutrientCommand { get; }
        public ICommand RemoveNutrientCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }

        public void StartNew()
        {
            _existing = null;
            Name = DoseLabel = Amount = string.Empty;
            SelectedNutrient = -1;
            Nutrients.Clear();
            Refresh();
        }

        public void Edit(Supplement supplement)
        {
            _existing = supplement;
            Name = supplement.Name;
            DoseLabel = supplement.DoseLabel;
            Amount = string.Empty;
            SelectedNutrient = -1;
            Nutrients.Replace(supplement.PerDose.Values
                .OrderBy(x => x.Key)
                .Select(x => Row(x.Key, x.Value)));
            Refresh();
        }

        private void Refresh()
        {
            Error = null;
            OnPropertiesChanged(nameof(Title), nameof(IsExisting), nameof(HasNutrients));
        }

        private static SupplementNutrientRow Row(Micronutrient nutrient, decimal amount)
        {
            var info = Micronutrients.Get(nutrient);
            return new SupplementNutrientRow(nutrient, amount, info.Name, $"{Format.Smart(amount)} {info.UnitSymbol}");
        }

        private void AddNutrient()
        {
            if (SelectedNutrient < 0) { Error = "Pick a nutrient."; return; }
            if (Parse.PositiveDecimal(Amount) is not { } amount) { Error = "Enter the amount per dose."; return; }

            var nutrient = Micronutrients.All[SelectedNutrient].Nutrient;
            var existing = Nutrients.FirstOrDefault(x => x.Nutrient == nutrient);
            if (existing != null) Nutrients.Remove(existing);
            Nutrients.Add(Row(nutrient, amount));

            Error = null;
            Amount = string.Empty;
            SelectedNutrient = -1;
            OnPropertyChanged(nameof(HasNutrients));
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name)) { Error = "Give the supplement a name."; return; }

            var supplement = new Supplement(_existing?.Id ?? Guid.NewGuid(), Name, DoseLabel,
                MicronutrientAmounts.From(Nutrients.Select(x => new KeyValuePair<Micronutrient, decimal>(x.Nutrient, x.Amount))));
            var saved = _existing == null ? await _supplements.Add(supplement) : await _supplements.Update(supplement);
            if (!saved) { Error = "The supplement couldn't be saved."; return; }

            await _navigation.PopAsync();
        }

        private async Task DeleteAsync()
        {
            if (_existing == null) return;
            if (!await _dialogs.ConfirmAsync("Delete supplement", $"Delete “{_existing.Name}”? Logged doses stay.", "Delete")) return;
            await _supplements.Delete(_existing.Id);
            await _navigation.PopAsync();
        }
    }
}
