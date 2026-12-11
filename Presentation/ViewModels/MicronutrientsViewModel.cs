using Presentation.Utils;
using ApplicationServices.DailySummary;
using System.Collections.ObjectModel;

namespace Presentation.ViewModels
{
    /// <summary>A micronutrient row: amount against the reference, plus how complete the data is.</summary>
    public sealed record MicronutrientItem(string Name, string Value, string Target, double Progress, string? Note, bool IsWarning)
    {
        public static MicronutrientItem From(MicronutrientStatus status)
        {
            var info = status.Info;
            var unit = info.UnitSymbol;
            var target = info.IsUpperLimit
                ? $" / max {Format.Smart(info.ReferenceAmount)} {unit}"
                : $" / {Format.Smart(info.ReferenceAmount)} {unit}";

            string? note;
            if (!status.HasData)
                note = "No data in today's foods";
            else if (status.IsOverLimit)
                note = $"Above the upper limit by {Format.Smart(status.Amount - info.ReferenceAmount)} {unit}";
            else if (status.Coverage < 0.005)
                note = "From supplements; today's foods have no data";
            else if (status.Coverage < 0.995)
                note = $"Data for {Math.Round(status.Coverage * 100):0} % of today's intake";
            else
                note = null;

            return new MicronutrientItem(
                info.Name,
                status.HasData ? Format.Smart(status.Amount) : Format.Missing,
                target,
                Math.Min(status.Progress, 1),
                note,
                status.IsOverLimit);
        }
    }

    public sealed class MicronutrientsViewModel : ViewModelBase, IActivatable
    {
        private readonly IDailySummaryService _summaries;
        private readonly TimeProvider _clock;
        private DateTime _date;

        public MicronutrientsViewModel(IDailySummaryService summaries, TimeProvider clock)
        {
            _summaries = summaries;
            _clock = clock;
            _date = clock.Today();
        }

        public string Subtitle => Format.RelativeDay(_date, _clock.Today()) +" · " + Format.LongDate(_date);
        public string CoverageText { get; private set; } = string.Empty;
        public ObservableCollection<MicronutrientItem> Items { get; } = new();

        public void Show(DateTime date)
        {
            _date = date.Date;
            OnPropertyChanged(nameof(Subtitle));
        }

        public async Task ActivateAsync()
        {
            var summary = await _summaries.GetDailySummaryAsync(_date);
            var withData = summary.Micronutrients.Count(x => x.HasData);

            Items.Replace(summary.Micronutrients.Select(MicronutrientItem.From));
            CoverageText = withData == 0
                ? "None of today's foods have micronutrient data yet. Scanned products and supplements usually do."
                : $"{withData} of {summary.Micronutrients.Count} nutrients have data. Reference amounts are adult daily values.";
            OnPropertyChanged(nameof(CoverageText));
        }
    }
}
