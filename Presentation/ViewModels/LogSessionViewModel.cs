using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.HealthPlan;
using Domain.Health;
using Domain.Tracking;
using Presentation.Navigation;
using Presentation.Utils;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Presentation.ViewModels
{
    /// <summary>
    /// Ticks off a planned session: what was actually done (prefilled with the plan) and, when the plan progresses
    /// by feedback, how it went. Both feed the next check-in.
    /// </summary>
    public sealed class LogSessionViewModel : ViewModelBase, IActivatable
    {
        private readonly IExercisePlanService _plan;
        private readonly IHealthPlanService _healthPlan;
        private readonly INavigationService _navigation;
        private readonly TimeProvider _clock;
        private PlannedExercise? _session;
        private DateTime _day;
        private string _sets = string.Empty, _reps = string.Empty, _weight = string.Empty, _minutes = string.Empty;
        private bool _showsRatings;
        private string? _error;

        public LogSessionViewModel(IExercisePlanService plan, IHealthPlanService healthPlan, INavigationService navigation, TimeProvider clock)
        {
            _clock = clock;
            _plan = plan;
            _healthPlan = healthPlan;
            _navigation = navigation;
            Ratings = new ObservableCollection<RatingOption>(new[]
            {
                new RatingOption(SessionRating.TooEasy, "Too easy"),
                new RatingOption(SessionRating.JustRight, "Just right"),
                new RatingOption(SessionRating.Hard, "Hard"),
                new RatingOption(SessionRating.CouldNotFinish, "Couldn't finish"),
            });
            // Tapping the chosen rating again clears it: rating is optional.
            SelectRatingCommand = new RelayCommand(x =>
            {
                var option = (RatingOption)x!;
                var on = !option.IsSelected;
                foreach (var other in Ratings) other.IsSelected = false;
                option.IsSelected = on;
            });
            SaveCommand = new AsyncRelayCommand(SaveAsync);
        }

        public string Title => _session?.Name ?? string.Empty;
        public string Subtitle => _session == null ? string.Empty
            : $"Planned {TrainingCheckInService.Detail(_session)} · {Format.RelativeDay(_day, _clock.Today()).ToLowerInvariant()}";
        public bool IsStrength => _session?.Sets != null;
        public bool IsTimed => _session != null && _session.Sets == null;
        public bool HasWeight => _session?.WeightKg != null;

        public string Sets { get => _sets; set => SetProperty(ref _sets, value); }
        public string Reps { get => _reps; set => SetProperty(ref _reps, value); }
        public string Weight { get => _weight; set => SetProperty(ref _weight, value); }
        public string Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }

        public ObservableCollection<RatingOption> Ratings { get; }
        public bool ShowsRatings { get => _showsRatings; private set => SetProperty(ref _showsRatings, value); }
        public SessionRating? Rating => Ratings.FirstOrDefault(x => x.IsSelected)?.Rating;

        public string? Error { get => _error; private set { if (SetProperty(ref _error, value)) OnPropertyChanged(nameof(HasError)); } }
        public bool HasError => !string.IsNullOrEmpty(Error);

        public ICommand SelectRatingCommand { get; }
        public ICommand SaveCommand { get; }

        /// <param name="session">The session as planned that day (progression applied).</param>
        public void Start(PlannedExercise session, DateTime day)
        {
            _session = session;
            _day = day.Date;
            Sets = session.Sets?.ToString() ?? string.Empty;
            Reps = session.Reps?.ToString() ?? string.Empty;
            Weight = session.WeightKg is { } kg ? Format.Smart(kg) : string.Empty;
            Minutes = session.Sets == null ? session.DurationMinutes?.ToString() ?? string.Empty : string.Empty;
            foreach (var option in Ratings) option.IsSelected = false;
            Error = null;
            OnPropertiesChanged(nameof(Title), nameof(Subtitle), nameof(IsStrength), nameof(IsTimed), nameof(HasWeight));
        }

        public async Task ActivateAsync()
        {
            var profile = await _healthPlan.GetProfileAsync();
            ShowsRatings = profile is { ProgressionMode: ProgressionMode.Feedback, Progression: not ProgressionRate.Off }
                || _session?.Progression?.ByFeedback == true;
        }

        private async Task SaveAsync()
        {
            if (_session is not { } session) return;
            SessionResult done;
            if (IsStrength)
            {
                var sets = Parse.NonNegativeInt(Sets);
                if (sets == null) { Error = "Sets must be a whole number, 0 or more."; return; }
                int? reps = null;
                if (session.Reps != null || !string.IsNullOrWhiteSpace(Reps))
                {
                    reps = Parse.NonNegativeInt(Reps);
                    if (reps == null) { Error = "Reps must be a whole number, 0 or more."; return; }
                }
                decimal? weight = null;
                if (!string.IsNullOrWhiteSpace(Weight))
                {
                    weight = Parse.NonNegativeDecimal(Weight);
                    if (weight == null) { Error = "The weight must be a number, 0 or more."; return; }
                }
                done = new SessionResult(sets, reps, weight);
            }
            else
            {
                var minutes = Parse.PositiveInt(Minutes);
                if (minutes == null) { Error = "Minutes must be a whole number above 0."; return; }
                done = new SessionResult(Minutes: minutes);
            }
            await _plan.LogSessionAsync(session, _day, Rating, done);
            await _navigation.PopAsync();
        }
    }
}
