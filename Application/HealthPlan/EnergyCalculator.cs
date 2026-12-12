using Domain.Health;
using System.Globalization;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>BMR, TDEE and the daily calorie target. Pure and deterministic.</summary>
    public static class EnergyCalculator
    {
        /// <summary>Approximate energy in one kg of body weight change.</summary>
        public const decimal KcalPerKg = 7700m;
        /// <summary>The largest deficit the plan will set, as a share of TDEE.</summary>
        public const decimal MaxDeficitShare = 0.25m;
        /// <summary>The deficit for a recomposition (same weight, less fat), as a share of TDEE.</summary>
        public const decimal RecompositionDeficitShare = 0.10m;

        public static decimal ActivityFactor(ActivityLevel level) => level switch
        {
            ActivityLevel.Sedentary => 1.2m,
            ActivityLevel.Light => 1.375m,
            ActivityLevel.Moderate => 1.55m,
            ActivityLevel.Active => 1.725m,
            ActivityLevel.VeryActive => 1.9m,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };

        /// <summary>Weekly change in percent of body weight.</summary>
        public static decimal RatePercentPerWeek(ChangeRate rate, bool losing) => (rate, losing) switch
        {
            (ChangeRate.Slow, true) => 0.25m,
            (ChangeRate.Medium, true) => 0.5m,
            (ChangeRate.Fast, true) => 1.0m,
            (ChangeRate.Slow, false) => 0.1m,
            (ChangeRate.Medium, false) => 0.25m,
            (ChangeRate.Fast, false) => 0.5m,
            _ => throw new ArgumentOutOfRangeException(nameof(rate)),
        };

        /// <summary>The lowest daily target the plan sets without medical supervision.</summary>
        public static decimal MinimumKcal(Sex sex) => sex == Sex.Male ? 1500m : 1200m;

        /// <summary>Mifflin-St Jeor, or Katch-McArdle when body fat is known (more accurate for lean or very heavy people).</summary>
        public static decimal Bmr(Sex sex, decimal weightKg, decimal heightCm, int age, decimal? bodyFatPercent, out string formula)
        {
            if (bodyFatPercent is { } bf)
            {
                formula = "Katch-McArdle";
                return 370m + 21.6m * weightKg * (1 - bf / 100m);
            }
            formula = "Mifflin-St Jeor";
            return 10m * weightKg + 6.25m * heightCm - 5m * age + (sex == Sex.Male ? 5m : -161m);
        }

        public static decimal Bmi(decimal weightKg, decimal heightCm)
        {
            var m = heightCm / 100m;
            return Math.Round(weightKg / (m * m), 1);
        }

        public static GoalDirection Direction(HealthProfile profile, decimal weightKg)
        {
            var target = profile.EffectiveTargetWeightKg(weightKg);
            if (target is { } t && Math.Abs(t - weightKg) >= 0.5m)
                return t < weightKg ? GoalDirection.Lose : GoalDirection.Gain;
            if (profile.BodyFatPercent is { } bf && profile.TargetBodyFatPercent is { } tbf && tbf < bf - 0.5m)
                return GoalDirection.Recomposition;
            return GoalDirection.Maintain;
        }

        /// <summary>The calorie target for a complete profile (see <see cref="PlanInputs.Check"/>).</summary>
        public static EnergyEstimate Estimate(HealthProfile profile, decimal weightKg, DateTime today)
        {
            var missing = PlanInputs.Check(profile, weightKg, today, PlanParts.CalorieTarget);
            if (missing.Count > 0)
                throw new InvalidOperationException("The profile is incomplete: " + string.Join(", ", missing.Select(x => x.Field)));

            var c = CultureInfo.CurrentCulture;
            var sex = profile.Sex!.Value;
            var notes = new List<PlanNote>();

            // The user's own figures replace the formulas.
            string formula;
            decimal bmr;
            if (profile.MeasuredBmrKcal is { } measured)
            {
                formula = "measured";
                bmr = Math.Round(measured);
            }
            else
            {
                bmr = Math.Round(Bmr(sex, weightKg, profile.HeightCm!.Value, profile.AgeOn(today)!.Value, profile.BodyFatPercent, out formula));
            }
            notes.Add(PlanNote.Info("bmr", $"Basal metabolic rate {bmr.ToString("N0", c)} kcal ({formula})."));

            decimal tdee;
            if (profile.MaintenanceKcal is { } maintenance)
            {
                tdee = Math.Round(maintenance);
                notes.Add(PlanNote.Info("tdee", $"Daily energy use {tdee.ToString("N0", c)} kcal (your own maintenance figure)."));
            }
            else
            {
                var activity = profile.ActivityLevel!.Value;
                var factor = ActivityFactor(activity);
                tdee = Math.Round(bmr * factor);
                notes.Add(PlanNote.Info("tdee", $"Daily energy use {tdee.ToString("N0", c)} kcal (BMR × {factor.ToString(c)} for {Describe(activity)} activity)."));
            }

            var direction = Direction(profile, weightKg);
            var target = profile.EffectiveTargetWeightKg(weightKg);
            decimal delta = 0;
            switch (direction)
            {
                case GoalDirection.Lose:
                {
                    var kgPerWeek = WeeklyChangeKg(profile, weightKg, losing: true);
                    delta = -kgPerWeek * KcalPerKg / 7m;
                    if (-delta > tdee * MaxDeficitShare)
                    {
                        delta = -tdee * MaxDeficitShare;
                        notes.Add(PlanNote.Warning("deficitCapped", $"The deficit is capped at {MaxDeficitShare:P0} of your daily energy use, so you'll lose a little slower than {kgPerWeek.ToString("0.0#", c)} kg per week."));
                    }
                    if (kgPerWeek >= weightKg * 0.01m - 0.005m)
                        notes.Add(PlanNote.Warning("fastLoss", "Losing 1 % of body weight per week or more is aggressive: expect more hunger and some muscle loss. Keep protein high and strength train."));
                    break;
                }
                case GoalDirection.Gain:
                {
                    var kgPerWeek = WeeklyChangeKg(profile, weightKg, losing: false);
                    delta = kgPerWeek * KcalPerKg / 7m;
                    if (kgPerWeek >= weightKg * 0.005m - 0.005m)
                        notes.Add(PlanNote.Warning("fastGain", "Gaining 0.5 % of body weight per week or more adds more fat along with muscle; about 0.25 % is usually enough."));
                    break;
                }
                case GoalDirection.Recomposition:
                    delta = -tdee * RecompositionDeficitShare;
                    notes.Add(PlanNote.Info("recomposition", "Your weight stays about the same while body fat drops: a small deficit, high protein and strength training."));
                    break;
            }

            var kcal = tdee + delta + profile.CalorieAdjustment;
            if (profile.CalorieAdjustment != 0)
                notes.Add(PlanNote.Info("adjusted", $"Adjusted by {profile.CalorieAdjustment.ToString("+#,0;-#,0", c)} kcal because your weight is changing {(profile.CalorieAdjustment < 0 ? "slower" : "faster")} than planned."));

            var minimum = MinimumKcal(sex);
            if (kcal < minimum)
            {
                kcal = minimum;
                notes.Add(PlanNote.Warning("calorieFloor", $"The target is held at {minimum.ToString("N0", c)} kcal, the lowest this app sets; progress will be slower than the chosen rate."));
            }
            kcal = Math.Round(kcal / 10m) * 10m;

            // The adjustment corrects the TDEE estimate, so the expected change is measured against TDEE + adjustment.
            var weeklyChange = Math.Round((kcal - (tdee + profile.CalorieAdjustment)) * 7m / KcalPerKg, 2);

            DateTime? eta = null;
            if (target is { } t && direction is GoalDirection.Lose or GoalDirection.Gain && weeklyChange != 0 && Math.Sign(weeklyChange) == Math.Sign(t - weightKg))
            {
                var weeks = Math.Abs(t - weightKg) / Math.Abs(weeklyChange);
                eta = today.Date.AddDays((double)Math.Ceiling(weeks * 7m));
            }

            notes.Add(direction switch
            {
                GoalDirection.Lose => PlanNote.Info("rate", $"Target {kcal.ToString("N0", c)} kcal: about {Math.Abs(weeklyChange).ToString("0.0#", c)} kg less per week{Eta(eta, c)}."),
                GoalDirection.Gain => PlanNote.Info("rate", $"Target {kcal.ToString("N0", c)} kcal: about {weeklyChange.ToString("0.0#", c)} kg more per week{Eta(eta, c)}."),
                _ => PlanNote.Info("rate", $"Target {kcal.ToString("N0", c)} kcal."),
            });

            if (target is { } tw)
            {
                var targetBmi = Bmi(tw, profile.HeightCm!.Value);
                if (targetBmi < 18.5m)
                    notes.Add(PlanNote.Warning("lowTargetBmi", $"A target of {tw.ToString("0.#", c)} kg is a BMI of {targetBmi.ToString("0.0", c)}, below the healthy range (18.5–25)."));
            }
            if (profile.TargetBodyFatPercent is { } tbf && tbf < (sex == Sex.Male ? 8m : 15m))
                notes.Add(PlanNote.Warning("lowTargetBodyFat", $"{tbf.ToString("0.#", c)} % body fat is below what is healthy to maintain for most {(sex == Sex.Male ? "men (8 %+)" : "women (15 %+)")}."));
            if (profile.AgeOn(today) < 18)
                notes.Add(PlanNote.Warning("minor", "These formulas are made for adults. Please plan weight changes with a doctor."));

            return new EnergyEstimate(bmr, formula, tdee, direction, kcal, weeklyChange, eta, profile.CalorieAdjustment, notes);
        }

        /// <summary>The planned change in kg per week (positive): the user's own pace, or the chosen rate's share of body weight.</summary>
        public static decimal WeeklyChangeKg(HealthProfile profile, decimal weightKg, bool losing) =>
            profile.WeeklyChangeKg ?? weightKg * RatePercentPerWeek(profile.Rate, losing) / 100m;

        private static string Eta(DateTime? eta, CultureInfo c) =>
            eta is { } date ? $", reaching your target around {date.ToString("MMMM yyyy", c)}" : string.Empty;

        private static string Describe(ActivityLevel level) => level switch
        {
            ActivityLevel.Sedentary => "sedentary",
            ActivityLevel.Light => "light",
            ActivityLevel.Moderate => "moderate",
            ActivityLevel.Active => "high",
            _ => "very high",
        };
    }
}
