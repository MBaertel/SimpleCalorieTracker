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

        /// <summary>
        /// What is missing or implausible, in the order a conversation would ask for it.
        /// Empty means a plan can be built.
        /// </summary>
        public static IReadOnlyList<MissingInput> Check(HealthProfile profile, decimal? weightKg, DateTime today)
        {
            var result = new List<MissingInput>();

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

            if (profile.ActivityLevel == null)
                result.Add(new(ActivityLevel, "How active are you day to day, apart from planned training (sedentary, light, moderate, active or very active)?"));

            if (weightKg is not { } weight)
                result.Add(new(CurrentWeightKg, "What do you weigh right now, in kg?"));
            else if (weight is < 30 or > 400)
                result.Add(new(CurrentWeightKg, "Weight should be between 30 and 400 kg. What do you weigh right now?"));

            if (profile.BodyFatPercent is { } bf && bf is < 3 or > 70)
                result.Add(new(BodyFatPercent, "Body fat should be between 3 and 70 %. What is your current body fat?"));
            if (profile.TargetBodyFatPercent is { } tbf && tbf is < 3 or > 70)
                result.Add(new(TargetBodyFatPercent, "Target body fat should be between 3 and 70 %. What body fat are you aiming for?"));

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

            if (profile.SessionsPerWeek is < 0 or > 7)
                result.Add(new(SessionsPerWeek, "How many training sessions per week (0–7)?"));
            if (profile.MinutesPerSession is < 10 or > 240)
                result.Add(new(MinutesPerSession, "How long can a session be, in minutes (10–240)?"));

            return result;
        }
    }
}
