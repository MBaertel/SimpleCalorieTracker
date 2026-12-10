using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    /// <summary>Less common inputs to <see cref="ExercisePlanGenerator"/>: unusual schedules, small libraries and settings.</summary>
    [TestClass]
    public class ExercisePlanGeneratorEdgeTests
    {
        private static ExerciseDefinition Strength(string name, MuscleGroups groups, int? reps = 10, int? minutes = null, bool favourite = false) =>
            new(Guid.NewGuid(), name, ExerciseCategory.Strength, groups, 4) { DefaultSets = 3, DefaultReps = reps, DefaultMinutes = minutes, IsFavourite = favourite };

        private static ExerciseDefinition Cardio(string name, bool intervals = false, int? minutes = null) =>
            new(Guid.NewGuid(), name, ExerciseCategory.Cardio, MuscleGroups.Legs, 7) { IsIntervals = intervals, DefaultMinutes = minutes };

        private static string Note(GeneratedExercisePlan plan, string code) => plan.Notes.Single(x => x.Code == code).Message;

        private static HealthProfile Profile(TrainingGoals goals, int sessions)
        {
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = goals;
            profile.SessionsPerWeek = sessions;
            return profile;
        }

        [TestMethod]
        public void Progression_rates_and_descriptions()
        {
            Assert.IsNull(ExercisePlanGenerator.Settings(ProgressionRate.Off));
            Assert.AreEqual(new ExercisePlanGenerator.ProgressionSettings(0.5m, 5m), ExercisePlanGenerator.Settings(ProgressionRate.Gentle));
            Assert.AreEqual(new ExercisePlanGenerator.ProgressionSettings(2m, 15m), ExercisePlanGenerator.Settings(ProgressionRate.Ambitious));

            StringAssert.Contains(ExercisePlanGenerator.DescribeProgression(ProgressionRate.Off), "stays the same");
            StringAssert.Contains(ExercisePlanGenerator.DescribeProgression(ProgressionRate.Gentle), "one more rep every two weeks");
            StringAssert.Contains(ExercisePlanGenerator.DescribeProgression(ProgressionRate.Steady), "one more rep each week");
            StringAssert.Contains(ExercisePlanGenerator.DescribeProgression(ProgressionRate.Ambitious), "2 more reps each week");
        }

        [TestMethod]
        [DataRow(-2, new DayOfWeek[0])]
        [DataRow(1, new[] { DayOfWeek.Wednesday })]
        [DataRow(2, new[] { DayOfWeek.Monday, DayOfWeek.Thursday })]
        [DataRow(4, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday })]
        [DataRow(5, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday })]
        [DataRow(6, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday })]
        [DataRow(9, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })]
        public void Default_day_patterns(int sessions, DayOfWeek[] expected)
        {
            CollectionAssert.AreEqual(expected, ExercisePlanGenerator.ChooseDays(sessions, Array.Empty<DayOfWeek>()).ToArray());
        }

        [TestMethod]
        public void Duplicate_preferred_days_count_once()
        {
            CollectionAssert.AreEqual(new[] { DayOfWeek.Monday, DayOfWeek.Sunday },
                ExercisePlanGenerator.ChooseDays(2, new[] { DayOfWeek.Sunday, DayOfWeek.Sunday }).ToArray());
        }

        [TestMethod]
        public void No_training_goal_plans_like_body_composition()
        {
            var library = BuiltInExercises.Create();

            var none = ExercisePlanGenerator.Generate(Profile(TrainingGoals.None, 3), library, 70);
            var composition = ExercisePlanGenerator.Generate(Profile(TrainingGoals.BodyComposition, 3), library, 70);

            CollectionAssert.AreEqual(composition.Sessions.Select(x => x.Name).ToArray(), none.Sessions.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void Session_structure_note_reflects_warm_up_and_cool_down()
        {
            var library = BuiltInExercises.Create();
            var profile = PlanProfiles.Female();

            profile.IncludeWarmUp = false;
            profile.IncludeCoolDown = false;
            Assert.AreEqual("Each session: 45 min training, no warm-up or cool-down.", Note(ExercisePlanGenerator.Generate(profile, library, 70), "structure"));

            profile.IncludeCoolDown = true;
            var coolDownOnly = ExercisePlanGenerator.Generate(profile, library, 70);
            Assert.AreEqual("Each session: 40 min training, 5 min cool-down.", Note(coolDownOnly, "structure"));
            Assert.IsFalse(coolDownOnly.Sessions.Any(x => x.ExerciseId == BuiltInExercises.WarmUp));

            profile.IncludeWarmUp = true;
            profile.IncludeCoolDown = false;
            Assert.AreEqual("Each session: 5 min warm-up, 40 min training.", Note(ExercisePlanGenerator.Generate(profile, library, 70), "structure"));
        }

        [TestMethod]
        public void A_single_intense_strength_session()
        {
            var profile = Profile(TrainingGoals.MuscleMass, 1);
            profile.Style = SessionStyle.Intense;

            var plan = ExercisePlanGenerator.Generate(profile, BuiltInExercises.Create(), 70);

            Assert.AreEqual("1 full-body strength session a week, 3 sets per exercise with short rests.", Note(plan, "split"));
            Assert.IsFalse(plan.Notes.Any(x => x.Code == "cardio"));
        }

        [TestMethod]
        public void Interval_cardio_falls_back_to_steady_formats()
        {
            var cycling = Cardio("Cycling");
            var profile = Profile(TrainingGoals.Stamina, 2);
            profile.Style = SessionStyle.Intense;

            var plan = ExercisePlanGenerator.Generate(profile, new[] { cycling, Strength("Squat", MuscleGroups.Legs) }, 70);

            var session = plan.Sessions.Single(x => x.Category == ExerciseCategory.Cardio);
            Assert.AreEqual("Cycling", session.Name);
            Assert.AreEqual(2, session.Days.Count);
            Assert.AreEqual("Builds stamina", session.Reason);
            StringAssert.Contains(Note(plan, "cardio"), "as intervals");
        }

        [TestMethod]
        public void Interval_sessions_keep_their_own_length()
        {
            var profile = Profile(TrainingGoals.Stamina, 1);
            profile.Style = SessionStyle.Intense;

            var plan = ExercisePlanGenerator.Generate(profile, new[] { Cardio("Sprints", intervals: true, minutes: 15) }, 70);

            var sprints = plan.Sessions.Single();
            Assert.AreEqual(15, sprints.DurationMinutes);
            Assert.AreEqual("Intervals", sprints.Reason);
        }

        [TestMethod]
        public void Without_any_cardio_the_cardio_days_stay_empty_with_a_warning()
        {
            var plan = ExercisePlanGenerator.Generate(Profile(TrainingGoals.Stamina, 2), new[] { Strength("Squat", MuscleGroups.Legs) }, 70);

            Assert.AreEqual(0, plan.Sessions.Count);
            StringAssert.Contains(Note(plan, "unfilled"), "cardio");
        }

        [TestMethod]
        public void Every_day_training_puts_mobility_on_the_last_day()
        {
            var yoga = new ExerciseDefinition(Guid.NewGuid(), "Evening yoga", ExerciseCategory.Mobility, MuscleGroups.Core, 2.5m) { IsFavourite = true };
            var library = BuiltInExercises.Create().Append(yoga).ToList();

            var plan = ExercisePlanGenerator.Generate(Profile(TrainingGoals.BodyComposition, 7), library, 70);

            var session = plan.Sessions.Single(x => x.Name == "Evening yoga");
            CollectionAssert.AreEqual(new[] { DayOfWeek.Sunday }, session.Days.ToArray());
            Assert.AreEqual(30, session.DurationMinutes);
            Assert.AreEqual("Favourite · recovery", session.Reason);
        }

        [TestMethod]
        public void Favourites_that_do_not_fit_the_plan_are_reported()
        {
            var library = BuiltInExercises.Create();
            foreach (var x in library.Where(x => x.Name is "Running")) x.IsFavourite = true;

            var one = ExercisePlanGenerator.Generate(Profile(TrainingGoals.MuscleMass, 3), library, 70);
            Assert.AreEqual("Not in this plan: Running. Add more sessions or a matching focus area to include it.", Note(one, "unusedFavourites"));

            foreach (var x in library.Where(x => x.Name is "Cycling")) x.IsFavourite = true;
            var two = ExercisePlanGenerator.Generate(Profile(TrainingGoals.MuscleMass, 3), library, 70);
            StringAssert.EndsWith(Note(two, "unusedFavourites"), "include them.");
        }

        [TestMethod]
        public void Strength_reps_and_timed_holds()
        {
            var lowRep = Strength("Pistol squat", MuscleGroups.Legs, reps: 6);
            var highRep = Strength("Wall sit", MuscleGroups.Glutes, reps: 10);
            var timed = Strength("Hollow hold", MuscleGroups.Core, reps: null, minutes: null);
            var profile = Profile(TrainingGoals.BodyComposition, 1);
            profile.Progression = ProgressionRate.Steady;

            var plan = ExercisePlanGenerator.Generate(profile, new[] { lowRep, highRep, timed }, 70);

            // Not building muscle: low-rep moves stay, others go to at least 12.
            Assert.AreEqual(6, plan.Sessions.Single(x => x.Name == "Pistol squat").Reps);
            Assert.AreEqual(12, plan.Sessions.Single(x => x.Name == "Wall sit").Reps);
            var hold = plan.Sessions.Single(x => x.Name == "Hollow hold");
            Assert.IsNull(hold.Reps);
            // No default length: sets × minutes per set, and it grows by duration up to double.
            Assert.AreEqual(3 * ExercisePlanGenerator.MinutesPerSet, hold.DurationMinutes);
            Assert.AreEqual(new ProposedProgression(0, 10m, null, null, 18), hold.Progression);
            Assert.AreEqual(new ProposedProgression(1m, 0, 10, 4, null), plan.Sessions.Single(x => x.Name == "Pistol squat").Progression);
        }

        [TestMethod]
        public void Several_reasons_for_leaving_exercises_out_are_listed()
        {
            var library = BuiltInExercises.Create();
            var profile = PlanProfiles.Female();
            profile.Equipment = Equipment.None;
            profile.Limitations = Limitations.Shoulders | Limitations.Wrists | Limitations.HighImpact;
            profile.ExcludedExerciseIds.Add(library.Single(x => x.Name == "Lunge").Id);

            var note = Note(ExercisePlanGenerator.Generate(profile, library, 70), "filtered");

            StringAssert.Contains(note, "they need equipment you don't have, they're hard on your shoulders, your wrists, high-impact or you excluded them.");
        }

        [TestMethod]
        public void A_single_reason_is_listed_alone()
        {
            var library = BuiltInExercises.Create();
            var profile = PlanProfiles.Female();
            profile.Equipment = Equipment.FullGym | Equipment.Pool;
            profile.Limitations = Limitations.Knees;

            var note = Note(ExercisePlanGenerator.Generate(profile, library, 70), "filtered");

            StringAssert.EndsWith(note, "left out: they're hard on your knees.");
        }
    }
}
