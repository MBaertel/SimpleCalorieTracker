using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class ExercisePlanGeneratorTests
    {
        private static IReadOnlyList<ExerciseDefinition> Library(params string[] favourites)
        {
            var library = BuiltInExercises.Create();
            foreach (var exercise in library.Where(x => favourites.Contains(x.Name))) exercise.IsFavourite = true;
            return library;
        }

        private static List<DayOfWeek> AllDays(GeneratedExercisePlan plan) => plan.Sessions.SelectMany(x => x.Days).Distinct().ToList();

        [TestMethod]
        public void Default_days_leave_rest_days_in_between()
        {
            CollectionAssert.AreEqual(new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
                ExercisePlanGenerator.ChooseDays(3, Array.Empty<DayOfWeek>()).ToArray());
        }

        [TestMethod]
        public void Preferred_days_come_first_and_are_topped_up()
        {
            CollectionAssert.AreEqual(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Saturday },
                ExercisePlanGenerator.ChooseDays(3, new[] { DayOfWeek.Saturday, DayOfWeek.Tuesday }).ToArray());
            // More preferred days than sessions: spread over them.
            CollectionAssert.AreEqual(new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
                ExercisePlanGenerator.ChooseDays(3, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday }).ToArray());
        }

        [TestMethod]
        public void Body_composition_mixes_strength_and_cardio()
        {
            var plan = ExercisePlanGenerator.Generate(PlanProfiles.Female(), Library(), 70);

            var cardioDays = plan.Sessions.Where(x => x.Category == ExerciseCategory.Cardio).SelectMany(x => x.Days).Distinct().ToList();
            var strengthDays = plan.Sessions.Where(x => x.Category == ExerciseCategory.Strength).SelectMany(x => x.Days).Distinct().ToList();
            Assert.AreEqual(1, cardioDays.Count);
            Assert.AreEqual(2, strengthDays.Count);
            Assert.AreEqual(3, AllDays(plan).Count);
        }

        [TestMethod]
        public void Muscle_mass_with_four_sessions_is_an_upper_lower_split()
        {
            var plan = ExercisePlanGenerator.Generate(PlanProfiles.Male(), Library(), 80);

            Assert.IsFalse(plan.Sessions.Any(x => x.Category == ExerciseCategory.Cardio));
            var squat = plan.Sessions.Single(x => x.Name == "Squat");
            var bench = plan.Sessions.Single(x => x.Name == "Bench press");
            // Lower days Tue/Fri, upper days Mon/Thu.
            CollectionAssert.AreEquivalent(new[] { DayOfWeek.Tuesday, DayOfWeek.Friday }, squat.Days.ToArray());
            CollectionAssert.AreEquivalent(new[] { DayOfWeek.Monday, DayOfWeek.Thursday }, bench.Days.ToArray());
            Assert.AreEqual(10, squat.Reps);
            Assert.AreEqual(3, squat.Sets);
        }

        [TestMethod]
        public void Five_or_more_strength_sessions_are_push_pull_legs()
        {
            var profile = PlanProfiles.Male();
            profile.SessionsPerWeek = 6;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 80);

            Assert.AreEqual(6, AllDays(plan).Count);
            StringAssert.StartsWith(plan.Notes.Single(x => x.Code == "split").Message, "6 strength sessions a week, split push / pull / legs");
        }

        [TestMethod]
        public void Favourites_are_chosen_first()
        {
            var plan = ExercisePlanGenerator.Generate(PlanProfiles.Female(), Library("Lunge", "Cycling"), 70);

            var lunge = plan.Sessions.Single(x => x.Name == "Lunge");
            StringAssert.StartsWith(lunge.Reason, "Favourite");
            Assert.AreEqual("Cycling", plan.Sessions.Single(x => x.Category == ExerciseCategory.Cardio).Name);
        }

        [TestMethod]
        public void Focus_areas_get_an_exercise_every_strength_day()
        {
            var profile = PlanProfiles.Female();
            profile.FocusAreas = MuscleGroups.Arms;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            var strengthDays = plan.Sessions.Where(x => x.Category == ExerciseCategory.Strength).SelectMany(x => x.Days).Distinct();
            foreach (var day in strengthDays)
                Assert.IsTrue(plan.Sessions.Any(x => x.Days.Contains(day) && x.Reason == "Focus · arms"), $"No arms exercise on {day}");
        }

        [TestMethod]
        public void Stamina_only_rotates_cardio()
        {
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.Stamina;
            profile.MinutesPerSession = 30;
            profile.Style = SessionStyle.Steady;
            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            CollectionAssert.AreEqual(new[] { "Running", "Cycling", "Rowing machine" }, plan.Sessions.Select(x => x.Name).ToArray());
            // MET 9.8 × 70 kg × 0.5 h
            Assert.AreEqual(343m, plan.Sessions[0].EstimatedCalories);
            Assert.AreEqual(30, plan.Sessions[0].DurationMinutes);
        }

        [TestMethod]
        public void Favourite_mobility_goes_on_a_rest_day()
        {
            var plan = ExercisePlanGenerator.Generate(PlanProfiles.Female(), Library("Yoga"), 70);

            var yoga = plan.Sessions.Single(x => x.Name == "Yoga");
            CollectionAssert.AreEqual(new[] { DayOfWeek.Tuesday }, yoga.Days.ToArray());
        }

        [TestMethod]
        public void The_same_inputs_give_the_same_plan()
        {
            string Describe(GeneratedExercisePlan p) => string.Join("|", p.Sessions.Select(x => $"{x.Name}:{string.Join(",", x.Days)}:{x.Sets}x{x.Reps}:{x.DurationMinutes}"));

            var profile = PlanProfiles.Male();
            Assert.AreEqual(Describe(ExercisePlanGenerator.Generate(profile, Library("Deadlift"), 80)),
                Describe(ExercisePlanGenerator.Generate(profile, Library("Deadlift"), 80)));
        }

        private static List<ExerciseDefinition> Used(GeneratedExercisePlan plan, IReadOnlyList<ExerciseDefinition> library) =>
            plan.Sessions.Select(s => library.Single(x => x.Id == s.ExerciseId)).ToList();

        [TestMethod]
        public void Only_exercises_for_the_available_equipment_are_used()
        {
            var profile = PlanProfiles.Male();
            profile.Equipment = Equipment.None;
            var library = Library();
            var plan = ExercisePlanGenerator.Generate(profile, library, 80);

            Assert.IsTrue(Used(plan, library).All(x => x.Equipment == Equipment.None), string.Join(", ", plan.Sessions.Select(x => x.Name)));
            Assert.IsTrue(plan.Sessions.Any(x => x.Name is "Lunge" or "Bodyweight squat"));
            Assert.IsTrue(plan.Notes.Any(x => x.Code == "filtered"));
        }

        [TestMethod]
        public void Limitations_leave_out_exercises_that_stress_those_areas()
        {
            var profile = PlanProfiles.Female();
            profile.Limitations = Limitations.Knees | Limitations.HighImpact;
            profile.TrainingGoals = TrainingGoals.Stamina | TrainingGoals.BodyComposition;
            var library = Library();
            var plan = ExercisePlanGenerator.Generate(profile, library, 70);

            var used = Used(plan, library);
            Assert.IsFalse(used.Any(x => x.Stresses.HasFlag(Limitations.Knees) || x.Stresses.HasFlag(Limitations.HighImpact)),
                string.Join(", ", used.Select(x => x.Name)));
            Assert.IsFalse(plan.Sessions.Any(x => x.Name is "Running" or "Squat"));
        }

        [TestMethod]
        public void Excluded_exercises_are_never_planned()
        {
            var profile = PlanProfiles.Male();
            profile.ExcludedExerciseIds.Add(BuiltInExercises.Squat);
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 80);

            Assert.IsFalse(plan.Sessions.Any(x => x.ExerciseId == BuiltInExercises.Squat));
            Assert.IsTrue(plan.Sessions.Any(x => x.Name == "Deadlift"));
        }

        [TestMethod]
        public void Experience_sets_volume_and_split()
        {
            var beginner = PlanProfiles.Male();
            beginner.Experience = ExperienceLevel.Beginner;
            var advanced = PlanProfiles.Male();
            advanced.Experience = ExperienceLevel.Advanced;

            var easy = ExercisePlanGenerator.Generate(beginner, Library(), 80);
            var hard = ExercisePlanGenerator.Generate(advanced, Library(), 80);

            Assert.IsTrue(easy.Sessions.Where(x => x.Category == ExerciseCategory.Strength).All(x => x.Sets == 2));
            Assert.IsTrue(hard.Sessions.Where(x => x.Category == ExerciseCategory.Strength).All(x => x.Sets == 4));
            // Beginners stay on full-body sessions at four a week; the others split upper/lower.
            StringAssert.StartsWith(easy.Notes.Single(x => x.Code == "split").Message, "4 full-body strength sessions");
            StringAssert.Contains(hard.Notes.Single(x => x.Code == "split").Message, "upper body / lower body");
        }

        [TestMethod]
        public void Warm_up_and_cool_down_frame_every_training_day()
        {
            var profile = PlanProfiles.Female();
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            var trainingDays = plan.Sessions.Where(x => x.Category != ExerciseCategory.Mobility).SelectMany(x => x.Days).Distinct().ToList();
            Assert.AreEqual("Warm-up", plan.Sessions[0].Name);
            Assert.AreEqual("Cool-down stretch", plan.Sessions[^1].Name);
            CollectionAssert.AreEquivalent(trainingDays, plan.Sessions[0].Days.ToList());
            // 45 min minus 5 + 5 leaves 35 for the cardio day.
            Assert.AreEqual(35, plan.Sessions.Single(x => x.Category == ExerciseCategory.Cardio).DurationMinutes);

            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            var bare = ExercisePlanGenerator.Generate(profile, Library(), 70);
            Assert.IsFalse(bare.Sessions.Any(x => x.Category == ExerciseCategory.Mobility));
            Assert.AreEqual(45, bare.Sessions.Single(x => x.Category == ExerciseCategory.Cardio).DurationMinutes);
        }

        [TestMethod]
        public void Session_style_picks_steady_or_interval_cardio()
        {
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.Stamina;
            var library = Library();

            profile.Style = SessionStyle.Intense;
            Assert.IsTrue(Used(ExercisePlanGenerator.Generate(profile, library, 70), library).Where(x => x.Category == ExerciseCategory.Cardio).All(x => x.IsIntervals));
            profile.Style = SessionStyle.Steady;
            Assert.IsTrue(Used(ExercisePlanGenerator.Generate(profile, library, 70), library).Where(x => x.Category == ExerciseCategory.Cardio).All(x => !x.IsIntervals));
            profile.Style = SessionStyle.Mixed;
            var mixed = Used(ExercisePlanGenerator.Generate(profile, library, 70), library).Where(x => x.Category == ExerciseCategory.Cardio).ToList();
            Assert.IsTrue(mixed.Any(x => x.IsIntervals) && mixed.Any(x => !x.IsIntervals));
        }

        [TestMethod]
        public void Progression_follows_the_chosen_rate()
        {
            var profile = PlanProfiles.Female();
            profile.Progression = ProgressionRate.Ambitious;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            var squat = plan.Sessions.First(x => x.Category == ExerciseCategory.Strength && x.Reps != null);
            Assert.AreEqual(2m, squat.Progression!.RepsPerWeek);
            Assert.AreEqual(squat.Reps + ExercisePlanGenerator.RepRange, squat.Progression.MaxReps);
            Assert.AreEqual(4, squat.Progression.MaxSets);
            Assert.AreEqual(15m, plan.Sessions.Single(x => x.Category == ExerciseCategory.Cardio).Progression!.DurationPercentPerWeek);
            Assert.IsNull(plan.Sessions[0].Progression); // the warm-up stays the same

            profile.Progression = ProgressionRate.Off;
            Assert.IsTrue(ExercisePlanGenerator.Generate(profile, Library(), 70).Sessions.All(x => x.Progression == null));
        }

        [TestMethod]
        public void Compound_moves_come_before_isolation_work()
        {
            var profile = PlanProfiles.Female();
            profile.Equipment = Equipment.Dumbbells | Equipment.PullUpBar;
            profile.ExcludedExerciseIds.Add(new Guid("e0000000-0000-0000-0000-000000000008")); // Lunge
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            var legs = plan.Sessions.First(x => x.Reason.StartsWith("legs"));
            Assert.AreNotEqual("Calf raise", legs.Name);
            StringAssert.EndsWith(plan.Notes.Single(x => x.Code == "filtered").Message,
                "exercises left out: they need equipment you don't have or you excluded them.");
            Assert.IsFalse(plan.Sessions.Any(x => x.Name == "Lunge"));
        }

        [TestMethod]
        public void A_slot_nothing_fits_goes_to_the_next_area()
        {
            // Bodyweight only, sparing the knees: calf raise is the only legs exercise left, and legs is a focus.
            var profile = PlanProfiles.Female();
            profile.Equipment = Equipment.None;
            profile.Limitations = Limitations.Knees;
            profile.FocusAreas = MuscleGroups.Legs;
            profile.Progression = ProgressionRate.Off;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            var monday = plan.Sessions.Where(x => x.Category == ExerciseCategory.Strength && x.Days.Contains(DayOfWeek.Monday)).ToList();
            Assert.AreEqual(3, monday.Count, string.Join(", ", monday.Select(x => x.Name)));
            Assert.IsFalse(plan.Notes.Any(x => x.Code == "unfilled"));
        }

        [TestMethod]
        public void No_sessions_means_no_plan()
        {
            var profile = PlanProfiles.Female();
            profile.SessionsPerWeek = 0;
            var plan = ExercisePlanGenerator.Generate(profile, Library(), 70);

            Assert.AreEqual(0, plan.Sessions.Count);
            Assert.AreEqual("noTraining", plan.Notes.Single().Code);
        }
    }
}
