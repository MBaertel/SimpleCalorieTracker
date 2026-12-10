using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class HealthPlanToolsEdgeTests
    {
        private static ProfileUpdate Everything => new()
        {
            Sex = Sex.Male,
            BirthDate = new DateTime(1985, 3, 4, 13, 30, 0),
            HeightCm = 182,
            ActivityLevel = ActivityLevel.Active,
            BodyFatPercent = 18,
            TargetWeightKg = 78,
            TargetBodyFatPercent = 14,
            Rate = ChangeRate.Slow,
            TrainingGoals = TrainingGoals.Stamina,
            FocusAreas = MuscleGroups.Back,
            SessionsPerWeek = 5,
            MinutesPerSession = 30,
            PreferredDays = new List<DayOfWeek> { DayOfWeek.Saturday },
            Experience = ExperienceLevel.Advanced,
            Equipment = Equipment.Dumbbells,
            Limitations = Limitations.Knees,
            Style = SessionStyle.Intense,
            IncludeWarmUp = false,
            IncludeCoolDown = false,
            Progression = ProgressionRate.Off,
        };

        [TestMethod]
        public void A_full_update_sets_every_field()
        {
            var update = Everything;
            var p = update.ApplyTo(null);

            Assert.AreEqual(Sex.Male, p.Sex);
            Assert.AreEqual(new DateTime(1985, 3, 4), p.BirthDate); // date only
            Assert.AreEqual(182m, p.HeightCm);
            Assert.AreEqual(ActivityLevel.Active, p.ActivityLevel);
            Assert.AreEqual(18m, p.BodyFatPercent);
            Assert.AreEqual(78m, p.TargetWeightKg);
            Assert.AreEqual(14m, p.TargetBodyFatPercent);
            Assert.AreEqual(ChangeRate.Slow, p.Rate);
            Assert.AreEqual(TrainingGoals.Stamina, p.TrainingGoals);
            Assert.AreEqual(MuscleGroups.Back, p.FocusAreas);
            Assert.AreEqual(5, p.SessionsPerWeek);
            Assert.AreEqual(30, p.MinutesPerSession);
            CollectionAssert.AreEqual(new[] { DayOfWeek.Saturday }, p.PreferredDays);
            Assert.AreNotSame(update.PreferredDays, p.PreferredDays);
            Assert.AreEqual(ExperienceLevel.Advanced, p.Experience);
            Assert.AreEqual(Equipment.Dumbbells, p.Equipment);
            Assert.AreEqual(Limitations.Knees, p.Limitations);
            Assert.AreEqual(SessionStyle.Intense, p.Style);
            Assert.IsFalse(p.IncludeWarmUp);
            Assert.IsFalse(p.IncludeCoolDown);
            Assert.AreEqual(ProgressionRate.Off, p.Progression);
        }

        [TestMethod]
        public void An_empty_update_copies_the_profile_unchanged()
        {
            var original = Everything.ApplyTo(null);

            var copy = new ProfileUpdate().ApplyTo(original);

            Assert.AreNotSame(original, copy);
            Assert.AreEqual(original.Sex, copy.Sex);
            Assert.AreEqual(original.HeightCm, copy.HeightCm);
            Assert.AreEqual(original.Style, copy.Style);
            Assert.AreEqual(original.IncludeWarmUp, copy.IncludeWarmUp);
            Assert.AreEqual(original.Progression, copy.Progression);
            CollectionAssert.AreEqual(original.PreferredDays, copy.PreferredDays);
        }

        [TestMethod]
        public void Updates_compare_by_value()
        {
            Assert.AreEqual(new ProfileUpdate { HeightCm = 170, Rate = ChangeRate.Fast }, new ProfileUpdate { HeightCm = 170, Rate = ChangeRate.Fast });
            Assert.AreNotEqual(new ProfileUpdate { HeightCm = 170 }, new ProfileUpdate { HeightCm = 171 });
        }

        [TestMethod]
        public async Task Missing_inputs_and_targets_without_a_profile()
        {
            var app = new TestApp();

            var missing = await app.Tools.GetMissingInputsAsync();
            var targets = await app.Tools.GetTargetsAsync();

            Assert.AreEqual(PlanInputs.Sex, missing[0].Field);
            Assert.AreEqual(UserGoals.Default.CaloriesPerDay, targets.Goals.CaloriesPerDay);
            Assert.AreEqual(GoalTargets.None, targets.LockedTargets);
        }

        [TestMethod]
        public async Task Applying_the_saved_profile_without_changes()
        {
            var app = new TestApp();
            await app.Tools.UpdateProfileAsync(new ProfileUpdate
            {
                Sex = Sex.Female, BirthDate = new DateTime(1990, 6, 15), HeightCm = 165,
                ActivityLevel = ActivityLevel.Moderate, CurrentWeightKg = 70, TargetWeightKg = 62,
            });

            var applied = await app.Tools.ApplyPlanAsync();
            Assert.AreEqual(1770m, applied.Goals.CaloriesPerDay);

            // Changes without a weigh-in are saved and applied; the weight log is untouched.
            var faster = await app.Tools.ApplyPlanAsync(new ProfileUpdate { Rate = ChangeRate.Fast });
            Assert.IsTrue(faster.Goals.CaloriesPerDay < 1770m);
            Assert.AreEqual(1, (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<WeightEntry>().Count());
            Assert.AreEqual(ChangeRate.Fast, (await app.HealthPlan.GetProfileAsync())!.Rate);
        }

        [TestMethod]
        public async Task Custom_exercises_get_category_defaults()
        {
            var app = new TestApp();

            var row = await app.Tools.AddCustomExerciseAsync(new NewExercise("Rowing outdoors", ExerciseCategory.Cardio, MuscleGroups.Back | MuscleGroups.Arms));
            var stretch = await app.Tools.AddCustomExerciseAsync(new NewExercise("Morning stretch", ExerciseCategory.Mobility, MuscleGroups.FullBody, IsFavourite: false));
            var press = await app.Tools.AddCustomExerciseAsync(new NewExercise("Landmine press", ExerciseCategory.Strength, MuscleGroups.Shoulders, Met: 6,
                Equipment: Equipment.Barbell, Stresses: Limitations.Shoulders, IsIntervals: true));

            Assert.AreEqual(7m, row.Met);
            Assert.AreEqual(2.5m, stretch.Met);
            Assert.IsFalse(stretch.IsFavourite);
            Assert.AreEqual(6m, press.Met);
            Assert.IsTrue(press.IsIntervals);
            Assert.IsFalse(press.IsBuiltIn);
            Assert.IsFalse(press.IsExcluded);
            Assert.IsTrue(press.SuitsUser); // a new profile has a full gym and no limitations

            var rowDefinition = (await app.Library.GetAsync(row.Id))!;
            Assert.IsNull(rowDefinition.DefaultSets);
            Assert.AreEqual(30, rowDefinition.DefaultMinutes);
            var pressDefinition = (await app.Library.GetAsync(press.Id))!;
            Assert.AreEqual(3, pressDefinition.DefaultSets);
            Assert.AreEqual(10, pressDefinition.DefaultReps);
            Assert.IsNull(pressDefinition.DefaultMinutes);
        }
    }
}
