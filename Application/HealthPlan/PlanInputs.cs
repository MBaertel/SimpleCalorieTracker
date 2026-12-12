using Domain.Health;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>Which inputs a plan still needs, and the plausibility checks on them.</summary>
    public static class PlanInputs
    {
        public const string Sex = "sex";
        public const string BirthDate = "birthDate";
        public const string HeightCm = "heightCm";
        public const string ActivityLevel = "activityLevel";
        public const string CurrentWeightKg = "currentWeightKg";
        public const string TargetWeightKg = "targetWeightKg";
        public const string BodyFatPercent = "bodyFatPercent";
        public const string TargetBodyFatPercent = "targetBodyFatPercent";
        public const string SessionsPerWeek = "sessionsPerWeek";
        public const string MinutesPerSession = "minutesPerSession";
        public const string WeeklyChangeKg = "weeklyChangeKg";
        public const string MeasuredBmrKcal = "measuredBmrKcal";
        public const string MaintenanceKcal = "maintenanceKcal";

        public const string Goals = "goals";

        /// <summary>
        /// What is missing or implausible for the parts of the plan the profile asks for, in the order a
        /// conversation would ask for it. Empty means a plan can be built.
        /// </summary>
        public static IReadOnlyList<MissingInput> Check(HealthProfile profile, decimal? weightKg, DateTime today) =>
            Check(profile, weightKg, today, profile.Parts);

        /// <summary>As above, for the given parts instead of the profile's own.</summary>
        public static IReadOnlyList<MissingInput> Check(HealthProfile profile, decimal? weightKg, DateTime today, PlanParts parts)
        {
            var result = new List<MissingInput>();
            var calories = (parts & PlanParts.CalorieTarget) != 0;
            var exercise = (parts & PlanParts.ExercisePlan) != 0;
            var activity = (parts & PlanParts.ActivityTargets) != 0;

            if (profile.Goals.HasFlag(HealthGoals.LoseWeight) && profile.Goals.HasFlag(HealthGoals.GainWeight))
                result.Add(new(Goals, "Losing and gaining weight don't go together. Which one do you want?"));

            // Body facts drive the calorie formulas; the exercise plan only needs the weight (for calories burned).
            if (calories)
            {
                if (profile.Sex == null)
                    result.Add(new(Sex, "Which sex should the calorie formulas use: female or male?"));

                if (profile.AgeOn(today) is not { } age)
                    result.Add(new(BirthDate, "When were you born?"));
                else if (age is < 13 or > 110)
                    result.Add(new(BirthDate, "That birth date gives an age the formulas don't cover (13–110). When were you born?"));

                if (profile.HeightCm is not { } height)
                    result.Add(new(HeightCm, "How tall are you, in cm?"));
                else if (height is < 100 or > 250)
                    result.Add(new(HeightCm, "Height should be between 100 and 250 cm. How tall are you?"));
            }

            // A known maintenance figure replaces BMR × activity (and the step target falls back to a default).
            if ((calories || activity) && profile.ActivityLevel == null && profile.MaintenanceKcal == null)
                result.Add(new(ActivityLevel, "How active are you day to day, apart from planned training (sedentary, light, moderate, active or very active)?"));

            if (profile.MeasuredBmrKcal is < 800 or > 4000)
                result.Add(new(MeasuredBmrKcal, "A measured BMR should be between 800 and 4,000 kcal. What was yours?"));
            if (profile.MaintenanceKcal is < 1000 or > 6000)
                result.Add(new(MaintenanceKcal, "Maintenance calories should be between 1,000 and 6,000 kcal. How many keep your weight steady?"));

            if (calories || exercise)
            {
                if (weightKg is not { } weight)
                    result.Add(new(CurrentWeightKg, "What do you weigh right now, in kg?"));
                else if (weight is < 30 or > 400)
                    result.Add(new(CurrentWeightKg, "Weight should be between 30 and 400 kg. What do you weigh right now?"));
            }

            if (profile.BodyFatPercent is { } bf && bf is < 3 or > 70)
                result.Add(new(BodyFatPercent, "Body fat should be between 3 and 70 %. What is your current body fat?"));
            if (profile.TargetBodyFatPercent is { } tbf && tbf is < 3 or > 70)
                result.Add(new(TargetBodyFatPercent, "Target body fat should be between 3 and 70 %. What body fat are you aiming for?"));

            // A target weight is needed when the goal is a different weight (or, for profiles from before the survey, always).
            if (calories && (profile.ChangesWeight || profile.Goals == HealthGoals.None))
            {
                var target = weightKg is { } w ? profile.EffectiveTargetWeightKg(w) : profile.TargetWeightKg;
                if (target is not { } t)
                {
                    var question = profile.TargetBodyFatPercent != null && profile.BodyFatPercent == null
                        ? "To work out a target weight from your body-fat goal I need your current body fat in %. Or what weight would you like to reach, in kg?"
                        : "What weight would you like to reach, in kg? (Or tell me your current and target body fat in %.)";
                    result.Add(new(TargetWeightKg, question));
                }
                else if (t is < 30 or > 400)
                    result.Add(new(TargetWeightKg, "The target weight should be between 30 and 400 kg. What would you like to weigh?"));
                else if (weightKg is { } now && profile.Goals.HasFlag(HealthGoals.LoseWeight) && t > now - 0.5m)
                    result.Add(new(TargetWeightKg, "To lose weight, the target should be below your current weight. What would you like to weigh?"));
                else if (weightKg is { } now2 && profile.Goals.HasFlag(HealthGoals.GainWeight) && t < now2 + 0.5m)
                    result.Add(new(TargetWeightKg, "To gain weight, the target should be above your current weight. What would you like to weigh?"));
            }

            if (profile.WeeklyChangeKg is { } pace && (pace < 0.05m || pace > 1.5m))
                result.Add(new(WeeklyChangeKg, "A pace should be between 0.05 and 1.5 kg per week. How fast would you like to go?"));

            if (exercise)
            {
                if (profile.SessionsPerWeek is < 0 or > 7)
                    result.Add(new(SessionsPerWeek, "How many training sessions per week (0–7)?"));
                if (profile.MinutesPerSession is < 10 or > 240)
                    result.Add(new(MinutesPerSession, "How long can a session be, in minutes (10–240)?"));
            }

            return result;
        }
    }
}
