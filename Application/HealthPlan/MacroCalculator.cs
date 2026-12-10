using Domain.Health;
using System.Globalization;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>Protein, fat and carbohydrate targets for a calorie target. Pure and deterministic.</summary>
    public static class MacroCalculator
    {
        public const decimal FatShare = 0.28m;
        public const decimal MinFatPerKg = 0.6m;

        public static MacroTargets Calculate(HealthProfile profile, decimal weightKg, decimal kcal, GoalDirection direction)
        {
            var c = CultureInfo.CurrentCulture;
            var notes = new List<PlanNote>();
            var buildingMuscle = profile.TrainingGoals.HasFlag(TrainingGoals.MuscleMass);
            var inDeficit = direction is GoalDirection.Lose or GoalDirection.Recomposition;

            // Protein scales with lean mass; without a body-fat figure, cap the reference weight at BMI 25
            // so heavier people don't get an unreasonably high target.
            decimal protein, perKg;
            var lean = profile.LeanMassKg(weightKg);
            var reference = weightKg;
            if (profile.HeightCm is { } h)
                reference = Math.Min(weightKg, 25m * (h / 100m) * (h / 100m));

            if (lean is { } leanKg)
            {
                perKg = inDeficit || buildingMuscle ? 2.2m : 2.0m;
                protein = leanKg * perKg;
                notes.Add(PlanNote.Info("protein", $"Protein {Math.Round(protein).ToString("N0", c)} g: {perKg.ToString(c)} g per kg of lean mass ({Math.Round(leanKg, 1).ToString(c)} kg)."));
            }
            else
            {
                perKg = direction switch
                {
                    GoalDirection.Maintain => buildingMuscle ? 1.8m : 1.6m,
                    _ => buildingMuscle ? 2.0m : 1.8m,
                };
                protein = reference * perKg;
                var basis = reference < weightKg ? $"of a reference weight of {Math.Round(reference).ToString(c)} kg" : "of body weight";
                notes.Add(PlanNote.Info("protein", $"Protein {Math.Round(protein).ToString("N0", c)} g: {perKg.ToString(c)} g per kg {basis}{(inDeficit ? ", higher to keep muscle while losing" : string.Empty)}."));
            }

            var minFat = MinFatPerKg * reference;
            var fat = Math.Max(FatShare * kcal / 9m, minFat);
            var carbs = (kcal - protein * 4m - fat * 9m) / 4m;
            if (carbs < 0)
            {
                fat = Math.Max(minFat, (kcal - protein * 4m) / 9m);
                carbs = Math.Max(0, (kcal - protein * 4m - fat * 9m) / 4m);
                notes.Add(PlanNote.Warning("lowCarbs", "Protein and the minimum fat take up nearly all the calories, so there is little room for carbohydrates."));
            }
            notes.Add(PlanNote.Info("fatCarbs", $"Fat {Math.Round(fat).ToString("N0", c)} g (about {FatShare:P0} of calories), carbohydrates fill the rest: {Math.Round(carbs).ToString("N0", c)} g."));

            return new MacroTargets(Math.Round(protein), Math.Round(carbs), Math.Round(fat), notes);
        }
    }
}
