using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Health;
using Domain.Tracking;
using System.Text.Json;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class HealthPlanToolsTests
    {
        private static T RoundTrip<T>(T value) =>
            JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, HealthPlanTools.JsonOptions), HealthPlanTools.JsonOptions)!;

        [TestMethod]
        public async Task A_conversation_fills_the_profile_step_by_step()
        {
            var app = new TestApp();

            var start = await app.Tools.GetProfileAsync();
            Assert.AreEqual(PlanInputs.Sex, start.MissingInputs[0].Field);

            await app.Tools.UpdateProfileAsync(new ProfileUpdate { Sex = Sex.Female, BirthDate = new DateTime(1990, 6, 15), HeightCm = 165 });
            var later = await app.Tools.UpdateProfileAsync(new ProfileUpdate { ActivityLevel = ActivityLevel.Moderate, CurrentWeightKg = 70, BodyFatPercent = 32, TargetBodyFatPercent = 25 });

            Assert.AreEqual(0, later.MissingInputs.Count);
            Assert.AreEqual(70m, later.CurrentWeightKg);
            Assert.AreEqual(165m, later.Profile.HeightCm); // kept from the first update
        }

        [TestMethod]
        public async Task What_ifs_are_previewed_without_saving()
        {
            var app = new TestApp();
            await app.Tools.UpdateProfileAsync(new ProfileUpdate
            {
                Sex = Sex.Female, BirthDate = new DateTime(1990, 6, 15), HeightCm = 165,
                ActivityLevel = ActivityLevel.Moderate, CurrentWeightKg = 70, TargetWeightKg = 62,
            });

            var medium = await app.Tools.PreviewPlanAsync();
            var fast = await app.Tools.PreviewPlanAsync(new ProfileUpdate { Rate = ChangeRate.Fast });

            Assert.IsTrue(fast.Energy!.TargetKcal < medium.Energy!.TargetKcal);
            Assert.AreEqual(ChangeRate.Medium, (await app.HealthPlan.GetProfileAsync())!.Rate);
            Assert.IsFalse(await app.HealthPlan.HasPlanAsync());
        }

        [TestMethod]
        public async Task The_assistant_applies_plans_and_sets_targets()
        {
            var app = new TestApp();
            var events = new List<GoalsChanged>();
            app.Bus.Subscribe<GoalsChanged>(e => { events.Add(e); return Task.CompletedTask; });

            var applied = await app.Tools.ApplyPlanAsync(new ProfileUpdate
            {
                Sex = Sex.Female, BirthDate = new DateTime(1990, 6, 15), HeightCm = 165,
                ActivityLevel = ActivityLevel.Moderate, CurrentWeightKg = 70, TargetWeightKg = 62,
            }, new Dictionary<GoalTargets, decimal> { [GoalTargets.Steps] = 12000 });
            var set = await app.Tools.SetTargetAsync(GoalTargets.Fat, 60);
            var unlocked = await app.Tools.UnlockTargetAsync(GoalTargets.Steps);

            Assert.AreEqual(1770m, applied.Goals.CaloriesPerDay);
            Assert.AreEqual(GoalTargets.Steps, applied.LockedTargets);
            Assert.AreEqual(GoalTargets.Steps | GoalTargets.Fat, set.LockedTargets);
            Assert.AreEqual(GoalTargets.Fat, unlocked.LockedTargets);
            Assert.AreEqual(9000, unlocked.Goals.StepsPerDay);
            Assert.IsTrue(events.All(x => x.Source == ChangeSource.Assistant));
        }

        [TestMethod]
        public async Task Exercises_can_be_searched_added_and_favourited()
        {
            var app = new TestApp();

            var legs = await app.Tools.SearchExercisesAsync(MuscleGroups.Legs, ExerciseCategory.Strength);
            Assert.AreEqual("Squat", legs[0].Name);
            Assert.IsTrue(legs.All(x => x.MuscleGroups.HasFlag(MuscleGroups.Legs)));

            var added = await app.Tools.AddCustomExerciseAsync(new NewExercise("Bouldering", ExerciseCategory.Strength, MuscleGroups.Back | MuscleGroups.Arms, 5.8m));
            await app.Tools.SetFavouriteAsync(BuiltInExercises.Squat, true);

            var favourites = await app.Tools.SearchExercisesAsync(favouritesOnly: true);
            CollectionAssert.AreEquivalent(new[] { "Squat", "Bouldering" }, favourites.Select(x => x.Name).ToArray());
            Assert.IsFalse(added.IsBuiltIn);
            Assert.AreEqual("Bouldering", (await app.Tools.SearchExercisesAsync(text: "boulder")).Single().Name);
        }

        [TestMethod]
        public async Task Training_preferences_and_exclusions_shape_the_plan()
        {
            var app = new TestApp();
            await app.Tools.UpdateProfileAsync(new ProfileUpdate
            {
                Sex = Sex.Female, BirthDate = new DateTime(1990, 6, 15), HeightCm = 165, ActivityLevel = ActivityLevel.Light,
                CurrentWeightKg = 70, TargetWeightKg = 64, Equipment = Equipment.Dumbbells, Limitations = Limitations.LowerBack,
                Experience = ExperienceLevel.Beginner, IncludeCoolDown = false,
            });
            var lunge = (await app.Tools.SearchExercisesAsync(text: "Lunge")).Single(x => x.Name == "Lunge");
            await app.Tools.SetExcludedAsync(lunge.Id, true);

            var plan = await app.Tools.PreviewPlanAsync();
            var deadlift = (await app.Tools.SearchExercisesAsync(text: "Deadlift")).First();

            Assert.IsFalse(plan.Sessions.Any(x => x.Name == "Lunge"));
            Assert.IsFalse(plan.Sessions.Any(x => x.Name == "Cool-down stretch"));
            Assert.IsTrue(plan.Sessions.Where(x => x.Category == ExerciseCategory.Strength).All(x => x.Sets == 2));
            Assert.IsFalse(deadlift.SuitsUser);
            Assert.IsTrue((await app.Tools.SearchExercisesAsync(text: "Lunge")).Single(x => x.Name == "Lunge").IsExcluded);
        }

        [TestMethod]
        public async Task Results_round_trip_through_json()
        {
            var app = new TestApp();
            await app.Tools.UpdateProfileAsync(new ProfileUpdate
            {
                Sex = Sex.Male, BirthDate = new DateTime(1996, 1, 1), HeightCm = 180, ActivityLevel = ActivityLevel.Active,
                CurrentWeightKg = 80, TargetWeightKg = 75, FocusAreas = MuscleGroups.Legs | MuscleGroups.Back,
                PreferredDays = new() { DayOfWeek.Monday, DayOfWeek.Thursday },
            });

            var proposal = await app.Tools.PreviewPlanAsync();
            var json = JsonSerializer.Serialize(proposal, HealthPlanTools.JsonOptions);
            var copy = RoundTrip(proposal);

            StringAssert.Contains(json, "\"focusAreas\":\"Legs, Back\"");
            StringAssert.Contains(json, "\"direction\":\"Lose\"");
            Assert.AreEqual(proposal.Energy!.TargetKcal, copy.Energy!.TargetKcal);
            Assert.AreEqual(proposal.Sessions.Count, copy.Sessions.Count);
            CollectionAssert.AreEqual(proposal.Sessions[0].Days.ToArray(), copy.Sessions[0].Days.ToArray());
            Assert.AreEqual(proposal.Profile.FocusAreas, copy.Profile.FocusAreas);
            Assert.AreEqual(proposal.Notes.Count, copy.Notes.Count);

            var update = RoundTrip(new ProfileUpdate { Rate = ChangeRate.Slow, TrainingGoals = TrainingGoals.Stamina | TrainingGoals.MuscleMass });
            Assert.AreEqual(TrainingGoals.Stamina | TrainingGoals.MuscleMass, update.TrainingGoals);
            Assert.IsNull(update.Sex);

            var progress = RoundTrip(await app.Tools.GetProgressAsync());
            Assert.AreEqual(80m, progress.CurrentWeightKg);
        }
    }
}
