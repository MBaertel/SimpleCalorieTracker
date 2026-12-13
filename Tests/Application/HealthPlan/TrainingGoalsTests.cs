using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class TrainingGoalsTests
    {
        private static readonly IReadOnlyList<ExerciseDefinition> Library = BuiltInExercises.Create();

        private static HealthProfile Profile(TrainingGoals goals, int sessions = 4) => new()
        {
            TrainingGoals = goals,
            SessionsPerWeek = sessions,
            MinutesPerSession = 45,
        };

        private static ExerciseDefinition Def(ProposedSession s) => Library.Single(x => x.Id == s.ExerciseId);

        /// <summary>The sessions planned on one day.</summary>
        private static List<ProposedSession> On(GeneratedExercisePlan plan, DayOfWeek day) => plan.Sessions.Where(x => x.Days.Contains(day)).ToList();

        private static List<DayOfWeek> MobilityDays(GeneratedExercisePlan plan) => plan.Sessions
            .Where(x => x.Category == ExerciseCategory.Mobility && x.ExerciseId != BuiltInExercises.WarmUp && x.ExerciseId != BuiltInExercises.CoolDown)
            .SelectMany(x => x.Days).Distinct()
            .Where(d => On(plan, d).All(s => s.Category == ExerciseCategory.Mobility))
            .ToList();

        [TestMethod]
        [DataRow(4, 2, 0, 0, 0, 0)]        // strength only
        [DataRow(3, 2, 1, 0, 0, 1)]        // the old strength/cardio mix: one cardio session
        [DataRow(4, 2, 0, 2, 2, 0)]        // strength and flexibility: half each
        [DataRow(3, 0, 0, 2, 3, 0)]        // flexibility only: all mobility
        [DataRow(3, 2, 2, 2, 1, 1)]        // all three: one of each
        [DataRow(2, 2, 2, 2, 1, 1)]        // more kinds than sessions: mobility and cardio, no strength
        [DataRow(5, 4, 1, 2, 1, 1)]
        public void Sessions_are_split_by_goal_weight(int total, int strength, int cardio, int mobility, int expectedMobility, int expectedCardio)
        {
            var (m, c) = ExercisePlanGenerator.SplitSessions(total, strength, cardio, mobility);
            Assert.AreEqual((expectedMobility, expectedCardio), (m, c));
        }

        [TestMethod]
        public void Flexibility_adds_mobility_sessions_and_stretches_after_strength()
        {
            var profile = Profile(TrainingGoals.MuscleMass | TrainingGoals.Flexibility);
            var plan = ExercisePlanGenerator.Generate(profile, Library, 70);

            var mobilityDays = MobilityDays(plan);
            Assert.AreEqual(2, mobilityDays.Count);
            StringAssert.StartsWith(plan.Notes.Single(x => x.Code == "mobility").Message, "2 mobility sessions a week for the whole body");
            // Mobility days have no warm-up or cool-down.
            var warmUp = plan.Sessions.Single(x => x.ExerciseId == BuiltInExercises.WarmUp);
            Assert.IsFalse(warmUp.Days.Intersect(mobilityDays).Any());
            Assert.AreEqual(2, warmUp.Days.Count);

            // A stretch flow fills the first mobility day; strength days end with two stretches.
            var flow = On(plan, mobilityDays.Single(d => !On(plan, d).Any(x => x.ExerciseId == BuiltInExercises.Yoga)));
            Assert.IsTrue(flow.Count >= 3 && flow.All(x => ExercisePlanGenerator.IsStretch(Def(x))));
            foreach (var day in warmUp.Days)
                Assert.AreEqual(2, On(plan, day).Count(x => x.Reason.StartsWith("Stretch · ")));
            // The second mobility day is a yoga session filling the time.
            var yoga = plan.Sessions.Single(x => x.ExerciseId == BuiltInExercises.Yoga);
            Assert.AreEqual(45, yoga.DurationMinutes);
            Assert.AreEqual("Mobility session", yoga.Reason);
        }

        [TestMethod]
        public void Stretches_stay_in_the_chosen_areas()
        {
            var profile = Profile(TrainingGoals.Flexibility, sessions: 1);
            profile.FlexibilityAreas = MobilityAreas.Hips | MobilityAreas.Hamstrings;
            var plan = ExercisePlanGenerator.Generate(profile, Library, 70);

            Assert.IsTrue(plan.Sessions.Count >= 3);
            Assert.IsTrue(plan.Sessions.All(x => Def(x).StretchesAny(MobilityAreas.Hips | MobilityAreas.Hamstrings)));
            // The areas take turns.
            Assert.IsTrue(plan.Sessions.Any(x => x.Reason == "Stretch · hips"));
            Assert.IsTrue(plan.Sessions.Any(x => x.Reason == "Stretch · hamstrings"));
            StringAssert.Contains(plan.Notes.Single(x => x.Code == "mobility").Message, "hips and hamstrings");
            Assert.IsFalse(plan.Sessions.Any(x => x.ExerciseId == BuiltInExercises.WarmUp));
        }

        [TestMethod]
        public void Limitations_keep_stretches_out_too()
        {
            var profile = Profile(TrainingGoals.Flexibility, sessions: 1);
            profile.FlexibilityAreas = MobilityAreas.Hips;
            profile.Limitations = Limitations.Knees;
            var plan = ExercisePlanGenerator.Generate(profile, Library, 70);

            Assert.IsTrue(plan.Sessions.Any());
            Assert.IsFalse(plan.Sessions.Any(x => Def(x).Stresses.HasFlag(Limitations.Knees)));
        }

        [TestMethod]
        public void Toning_shapes_the_focus_areas_with_more_volume_and_higher_reps()
        {
            var profile = Profile(TrainingGoals.Toning, sessions: 3);
            profile.FocusAreas = MuscleGroups.Glutes;
            var plan = ExercisePlanGenerator.Generate(profile, Library, 70);

            var shaping = plan.Sessions.Where(x => x.Reason == "Shape · glutes").ToList();
            Assert.IsTrue(shaping.Count >= 2);
            Assert.IsTrue(shaping.All(x => Def(x).Works(MuscleGroups.Glutes)));
            Assert.IsTrue(shaping.Where(x => x.Reps != null).All(x => x.Reps >= 12));
            foreach (var day in shaping.SelectMany(x => x.Days).Distinct())
                Assert.AreEqual(2, On(plan, day).Count(x => x.Reason == "Shape · glutes"));
            StringAssert.StartsWith(plan.Notes.Single(x => x.Code == "shape").Message, "Shaping glutes");
            // Toning alone is strength work.
            Assert.IsFalse(plan.Sessions.Any(x => x.Category == ExerciseCategory.Cardio));
        }

        [TestMethod]
        public void Posture_starts_every_strength_day_with_posture_work()
        {
            var profile = Profile(TrainingGoals.Posture | TrainingGoals.MuscleMass, sessions: 3);
            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            var plan = ExercisePlanGenerator.Generate(profile, Library, 70);

            var days = plan.Sessions.SelectMany(x => x.Days).Distinct().ToList();
            Assert.AreEqual(3, days.Count);
            foreach (var day in days)
                Assert.IsTrue(On(plan, day).Any(x => x.Reason == "Posture" && Def(x).IsPosture));
            Assert.IsTrue(plan.Notes.Any(x => x.Code == "posture"));
        }

        [TestMethod]
        public void Favourite_routines_take_the_mobility_days()
        {
            var library = BuiltInExercises.Create();
            library.Single(x => x.Id == BuiltInExercises.Pilates).IsFavourite = true;
            var profile = Profile(TrainingGoals.Flexibility, sessions: 2);
            var plan = ExercisePlanGenerator.Generate(profile, library, 70);

            var pilates = plan.Sessions.Single();
            Assert.AreEqual(BuiltInExercises.Pilates, pilates.ExerciseId);
            Assert.AreEqual(2, pilates.Days.Count);
            Assert.AreEqual("Favourite · mobility", pilates.Reason);
        }

        [TestMethod]
        public void Without_flexibility_favourite_mobility_still_goes_on_a_rest_day()
        {
            var library = BuiltInExercises.Create();
            library.Single(x => x.Id == BuiltInExercises.Yoga).IsFavourite = true;
            var plan = ExercisePlanGenerator.Generate(Profile(TrainingGoals.MuscleMass, sessions: 3), library, 70);

            Assert.AreEqual("Favourite · recovery", plan.Sessions.Single(x => x.ExerciseId == BuiltInExercises.Yoga).Reason);
            Assert.IsFalse(plan.Notes.Any(x => x.Code == "mobility"));
        }
    }
}
