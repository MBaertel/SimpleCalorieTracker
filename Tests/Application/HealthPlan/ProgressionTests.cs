using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class ProgressionTests
    {
        private static readonly DateTime Start = new(2026, 12, 7);

        private static PlannedExercise Strength(int? weight = null, decimal repsPerWeek = 1) =>
            new(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday })
            {
                Sets = 3, Reps = weight == null ? 10 : 8, WeightKg = weight, DurationMinutes = 9, EstimatedCalories = 50,
                Progression = new Progression(Start, repsPerWeek, 0, weight == null ? 14 : 12, 4, null),
            };

        [TestMethod]
        public void Week_one_is_the_stored_session()
        {
            var squat = Strength();
            var now = squat.AsOf(Start.AddDays(6));

            Assert.AreEqual(3, now.Sets);
            Assert.AreEqual(10, now.Reps);
            Assert.AreEqual(squat.Id, now.Id);
            Assert.AreEqual(3, squat.AsOf(Start.AddDays(-20)).Sets);
        }

        [TestMethod]
        public void Reps_climb_then_an_extra_set_starts_the_range_over()
        {
            var squat = Strength();

            Assert.AreEqual(14, squat.AsOf(Start.AddDays(28)).Reps);
            var week5 = squat.AsOf(Start.AddDays(35));
            Assert.AreEqual(4, week5.Sets);
            Assert.AreEqual(10, week5.Reps);
            Assert.AreEqual(12, week5.DurationMinutes);
            Assert.AreEqual(67m, week5.EstimatedCalories);
            // Out of sets: stay at the top of the range.
            var week10 = squat.AsOf(Start.AddDays(70));
            Assert.AreEqual(4, week10.Sets);
            Assert.AreEqual(14, week10.Reps);
            // The stored session is unchanged.
            Assert.AreEqual(10, squat.Reps);
        }

        [TestMethod]
        public void A_gentle_rate_adds_a_rep_every_two_weeks()
        {
            var squat = Strength(repsPerWeek: 0.5m);

            Assert.AreEqual(10, squat.AsOf(Start.AddDays(7)).Reps);
            Assert.AreEqual(11, squat.AsOf(Start.AddDays(14)).Reps);
        }

        [TestMethod]
        public void With_a_weight_the_step_is_more_weight()
        {
            var squat = Strength(weight: 60);
            var week5 = squat.AsOf(Start.AddDays(35));

            Assert.AreEqual(3, week5.Sets);
            Assert.AreEqual(8, week5.Reps);
            Assert.AreEqual(61.5m, week5.WeightKg);
        }

        [TestMethod]
        public void Timed_sessions_grow_up_to_their_limit()
        {
            var run = new PlannedExercise(Guid.NewGuid(), "Running", new[] { DayOfWeek.Friday })
            {
                DurationMinutes = 30, EstimatedCalories = 343,
                Progression = new Progression(Start, 0, 10, null, null, 45),
            };

            var week3 = run.AsOf(Start.AddDays(21));
            Assert.AreEqual(39, week3.DurationMinutes);
            Assert.AreEqual(446m, week3.EstimatedCalories);
            Assert.AreEqual(45, run.AsOf(Start.AddDays(70)).DurationMinutes);
        }
    }
}
