using Domain.Health;

namespace Tests.Application.HealthPlan
{
    internal static class PlanProfiles
    {
        /// <summary>Female, 36 on TestApp.Now, 165 cm, moderately active, 70 → 62 kg at medium pace.</summary>
        public static HealthProfile Female() => new()
        {
            Sex = Sex.Female,
            BirthDate = new DateTime(1990, 6, 15),
            HeightCm = 165,
            ActivityLevel = ActivityLevel.Moderate,
            TargetWeightKg = 62,
            Rate = ChangeRate.Medium,
            TrainingGoals = TrainingGoals.BodyComposition,
            SessionsPerWeek = 3,
            MinutesPerSession = 45,
        };

        /// <summary>Male, 30 on TestApp.Now, 180 cm, sedentary.</summary>
        public static HealthProfile Male() => new()
        {
            Sex = Sex.Male,
            BirthDate = new DateTime(1996, 1, 1),
            HeightCm = 180,
            ActivityLevel = ActivityLevel.Sedentary,
            TargetWeightKg = 80,
            Rate = ChangeRate.Medium,
            TrainingGoals = TrainingGoals.MuscleMass,
            SessionsPerWeek = 4,
            MinutesPerSession = 60,
        };
    }
}
