using ApplicationLibrary.HealthPlan;
using Domain.Health;
using Presentation.Navigation;
using Presentation.Services;
using Presentation.Utils;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>One of the four answers to "how did it go?".</summary>
    public sealed class RatingOption : ViewModelBase
    {
        private bool _isSelected;

        public RatingOption(SessionRating rating, string label)
        {
            Rating = rating;
            Label = label;
        }

        public SessionRating Rating { get; }
        public string Label { get; }
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    }

    /// <summary>A choice for a session that was too hard: keep it, or one of the swaps.</summary>
    public sealed class SwapChoice : ViewModelBase
    {
        private bool _isSelected;

        /// <param name="index">Index into the service's swaps; null keeps the session.</param>
        public SwapChoice(int? index, string label, string detail)
        {
            Index = index;
            Label = label;
            Detail = detail;
        }

        public int? Index { get; }
        public string Label { get; }
        public string Detail { get; }
        public bool HasDetail => Detail.Length > 0;
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    }

    /// <summary>A session in the check-in: how it went, and swaps when it was too hard.</summary>
    public sealed class CheckInSessionItem : ViewModelBase
    {
        private readonly Func<CheckInSessionItem, Task> _onRated;

        public CheckInSessionItem(CheckInItem item, Func<CheckInSessionItem, Task> onRated)
        {
            Id = item.Session.Id;
            Name = item.Session.Name;
            Detail = TrainingCheckInService.Detail(item.Session);
            Summary = SummaryOf(item);
            CanProgress = item.Adjustable;
            _onRated = onRated;
            Ratings = new ObservableCollection<RatingOption>(new[]
            {
                new RatingOption(SessionRating.TooEasy, "Too easy"),
                new RatingOption(SessionRating.JustRight, "Just right"),
                new RatingOption(SessionRating.Hard, "Hard"),
                new RatingOption(SessionRating.CouldNotFinish, "Couldn't finish"),
            });
            foreach (var option in Ratings) option.IsSelected = option.Rating == item.SuggestedRating;
        }

        public Guid Id { get; }
        public string Name { get; }
        public string Detail { get; }
        /// <summary>"Done 2 of 3 · rated hard twice".</summary>
        public string Summary { get; }
        /// <summary>The rating moves its level (it progresses by feedback); otherwise only a swap changes it.</summary>
        public bool CanProgress { get; }
        public ObservableCollection<RatingOption> Ratings { get; }
        public SessionRating Rating => Ratings.First(x => x.IsSelected).Rating;
        public bool WasTooHard => Rating is SessionRating.Hard or SessionRating.CouldNotFinish;

        public ObservableCollection<SwapChoice> Swaps { get; } = new();
        public bool HasSwaps => WasTooHard && Swaps.Count > 1;
        public int? Swap => HasSwaps ? Swaps.FirstOrDefault(x => x.IsSelected)?.Index : null;

        /// <summary>What happens with the chosen rating, e.g. "Two steps up".</summary>
        public string Outcome => Swap != null ? "Swapped" : !CanProgress ? "Stays as it is" : Rating switch
        {
            SessionRating.TooEasy => "Two steps up",
            SessionRating.JustRight => "One step up",
            SessionRating.Hard => "Stays the same",
            _ => "One step back",
        };

        internal async Task SelectAsync(RatingOption option)
        {
            foreach (var other in Ratings) other.IsSelected = other == option;
            await _onRated(this);
            Changed();
        }

        internal void SelectSwap(SwapChoice choice)
        {
            foreach (var other in Swaps) other.IsSelected = other == choice;
            Changed();
        }

        internal void Changed() => OnPropertiesChanged(nameof(WasTooHard), nameof(HasSwaps), nameof(Outcome));

        private static string SummaryOf(CheckInItem item)
        {
            var parts = new List<string> { $"Done {item.Done} of {item.Planned}" };
            if (item.Ratings.Count > 0)
                parts.Add("rated " + string.Join(", ", item.Ratings.GroupBy(x => x).OrderByDescending(g => g.Count())
                    .Select(g => g.Count() == 1 ? RatingName(g.Key) : $"{RatingName(g.Key)} ×{g.Count()}")));
            if (item.FellShort > 0) parts.Add($"less than planned {Times(item.FellShort)}");
            if (item.DidMore > 0) parts.Add($"more than planned {Times(item.DidMore)}");
            if (item.Ratings.Count == 0 && item.FellShort == 0 && item.DidMore == 0) parts.Add("not rated");
            if (item.LastDone is { } last) parts.Add($"last {last}");
            return string.Join(" · ", parts);
        }

        private static string Times(int count) => count switch { 1 => "once", 2 => "twice", _ => $"{count} times" };

        internal static string RatingName(SessionRating rating) => rating switch
        {
            SessionRating.TooEasy => "too easy",
            SessionRating.JustRight => "just right",
            SessionRating.Hard => "hard",
            _ => "couldn't finish",
        };
    }

    /// <summary>
    /// The periodic training check-in: each session with how often it was done and how it was rated, a rating to
    /// confirm or change, and (for sessions that were too hard) shorter or gentler swaps to pick from.
    /// </summary>
    public sealed class CheckInViewModel : ViewModelBase, IActivatable
    {
        private readonly ITrainingCheckInService _checkIns;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private bool _loaded;
        private string _periodText = string.Empty;
        private string? _error;

        public CheckInViewModel(ITrainingCheckInService checkIns, INavigationService navigation, IDialogService dialogs)
        {
            _checkIns = checkIns;
            _navigation = navigation;
            _dialogs = dialogs;
            SelectRatingCommand = new AsyncRelayCommand(x => SelectRatingAsync((RatingOption)x!));
            SelectSwapCommand = new RelayCommand(x => SelectSwap((SwapChoice)x!));
            ApplyCommand = new AsyncRelayCommand(ApplyAsync);
            LaterCommand = new AsyncRelayCommand(_navigation.PopAsync);
        }

        public string PeriodText { get => _periodText; private set => SetProperty(ref _periodText, value); }
        public ObservableCollection<CheckInSessionItem> Sessions { get; } = new();
        public bool HasSessions => Sessions.Count > 0;
        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand SelectRatingCommand { get; }
        public ICommand SelectSwapCommand { get; }
        public ICommand ApplyCommand { get; }
        public ICommand LaterCommand { get; }

        public async Task ActivateAsync()
        {
            if (_loaded) return;
            _loaded = true;
            var checkIn = await _checkIns.GetCheckInAsync(onlyIfDue: false);
            if (checkIn == null)
            {
                PeriodText = "There is no plan to check in on yet.";
                return;
            }
            PeriodText = $"{Format.ShortDate(checkIn.From)} – {Format.ShortDate(checkIn.To)}: confirm or change how each session went. "
                + "Sessions that felt hard can be swapped.";
            Sessions.Replace(checkIn.Items.Select(x => new CheckInSessionItem(x, LoadSwapsAsync)));
            foreach (var session in Sessions.Where(x => x.WasTooHard)) await LoadSwapsAsync(session);
            OnPropertyChanged(nameof(HasSessions));
        }

        private Task SelectRatingAsync(RatingOption option) =>
            Sessions.First(x => x.Ratings.Contains(option)).SelectAsync(option);

        private void SelectSwap(SwapChoice choice) => Sessions.First(x => x.Swaps.Contains(choice)).SelectSwap(choice);

        /// <summary>Swaps are only offered once a session is rated hard or not finished.</summary>
        private async Task LoadSwapsAsync(CheckInSessionItem session)
        {
            if (!session.WasTooHard || session.Swaps.Count > 0) return;
            var swaps = await _checkIns.GetSwapsAsync(session.Id);
            var choices = new List<SwapChoice> { new(null, "Keep it", session.CanProgress ? "Stays at this level" : string.Empty) { IsSelected = true } };
            choices.AddRange(swaps.Select((x, i) => new SwapChoice(i, x.Label, x.Reason)));
            session.Swaps.Replace(choices);
            session.Changed();
        }

        private async Task ApplyAsync()
        {
            Error = null;
            CheckInResult result;
            try
            {
                result = await _checkIns.ApplyAsync(Sessions.Select(x => new CheckInAnswer(x.Id, x.Rating, x.Swap)).ToList());
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                Error = ex.Message;
                return;
            }
            if (result.Changes.Count > 0)
                await _dialogs.AlertAsync("Check-in done", string.Join("\n", result.Changes));
            await _navigation.PopAsync();
        }
    }
}
