using Domain.Tracking;

namespace Tests.Domain
{
    /// <summary>Edge cases of <see cref="PlannedExercise.AsOf"/> not covered by the plan-level progression tests.</summary>
    [TestClass]
    public class PlannedExerciseProgressionTests
    {
        private static readonly DateTime Start = new(2026, 1, 5); // a Monday

        private static DateTime Week(int n) => Start.AddDays(7 * n);

        private static PlannedExercise Session(Progression? progression = null) =>
            new(Guid.NewGuid(), "  Session ", new[] { DayOfWeek.Monday, DayOfWeek.Thursday }) { Progression = progression };

        [TestMethod]
        public void Without_progression_or_in_week_one_the_copy_is_unchanged()
        {
            var plain = Session();
            plain.Reps = 10;
            var copy = plain.AsOf(Week(10));
            Assert.AreNotSame(plain, copy);
            Assert.AreEqual(plain.Id, copy.Id);
            Assert.AreEqual("Session", copy.Name);
            Assert.AreEqual(10, copy.Reps);

            var progressing = Session(new Progression(Start, 1, 10, 12, 4, 60));
            progressing.Reps = 8;
            // Before the start counts as week 0, too.
            Assert.AreEqual(8, progressing.AsOf(Start.AddDays(-30)).Reps);
            Assert.AreEqual(8, progressing.AsOf(Start.AddDays(6)).Reps);
        }

        [TestMethod]
        public void Reps_alone_climb_and_wrap_without_sets_or_weight()
        {
            var s = Session(new Progression(Start, 1, 0, 10, null, null));
            s.Reps = 8;

            Assert.AreEqual(10, s.AsOf(Week(2)).Reps);
            // Cycle of 3 (8, 9, 10): week 3 wraps back to 8.
            var wrapped = s.AsOf(Week(3));
            Assert.AreEqual(8, wrapped.Reps);
            Assert.IsNull(wrapped.Sets);
            Assert.IsNull(wrapped.WeightKg);
        }

        [TestMethod]
        public void Without_a_set_cap_sets_stay_and_reps_stay_at_the_top()
        {
            var s = Session(new Progression(Start, 1, 0, 10, MaxSets: null, MaxMinutes: null));
            s.Reps = 8;
            s.Sets = 3;
            s.DurationMinutes = 12;
            s.EstimatedCalories = 120;

            var later = s.AsOf(Week(5));

            Assert.AreEqual(3, later.Sets);
            Assert.AreEqual(10, later.Reps);
            Assert.AreEqual(12, later.DurationMinutes);
            Assert.AreEqual(120m, later.EstimatedCalories);
        }

        [TestMethod]
        public void Extra_sets_stretch_the_duration_and_calories()
        {
            var s = Session(new Progression(Start, 1, 0, 10, MaxSets: 5, MaxMinutes: null));
            s.Reps = 8;
            s.Sets = 2;
            s.DurationMinutes = 10;
            s.EstimatedCalories = 50;

            // Week 3: gained 3 -> one step -> 3 sets, reps back to 8.
            var later = s.AsOf(Week(3));

            Assert.AreEqual(3, later.Sets);
            Assert.AreEqual(8, later.Reps);
            Assert.AreEqual(15, later.DurationMinutes);
            Assert.AreEqual(75m, later.EstimatedCalories);
        }

        [TestMethod]
        public void Zero_base_sets_do_not_scale_the_duration()
        {
            var s = Session(new Progression(Start, 1, 0, 10, MaxSets: 4, MaxMinutes: null));
            s.Reps = 8;
            s.Sets = 0;
            s.DurationMinutes = 10;

            var later = s.AsOf(Week(3));

            Assert.AreEqual(1, later.Sets);
            Assert.AreEqual(10, later.DurationMinutes);
        }

        [TestMethod]
        public void Duration_grows_without_cap_when_no_max_is_set()
        {
            var s = Session(new Progression(Start, 0, 10, null, null, MaxMinutes: null));
            s.DurationMinutes = 30;
            s.EstimatedCalories = 300;

            var later = s.AsOf(Week(3));

            Assert.AreEqual(39, later.DurationMinutes);
            Assert.AreEqual(390m, later.EstimatedCalories);
        }

        [TestMethod]
        public void Duration_is_capped_but_never_below_the_base()
        {
            var s = Session(new Progression(Start, 0, 50, null, null, MaxMinutes: 20));
            s.DurationMinutes = 30;

            Assert.AreEqual(30, s.AsOf(Week(4)).DurationMinutes);
        }

        [TestMethod]
        public void Nothing_to_progress_leaves_the_session_as_is()
        {
            // Duration progression without a duration.
            var noDuration = Session(new Progression(Start, 0, 10, null, null, null));
            noDuration.EstimatedCalories = 200;
            var a = noDuration.AsOf(Week(4));
            Assert.IsNull(a.DurationMinutes);
            Assert.AreEqual(200m, a.EstimatedCalories);

            // A duration but no growth rate.
            var flat = Session(new Progression(Start, 0, 0, null, null, null));
            flat.DurationMinutes = 25;
            flat.EstimatedCalories = 200;
            var b = flat.AsOf(Week(4));
            Assert.AreEqual(25, b.DurationMinutes);
            Assert.AreEqual(200m, b.EstimatedCalories);

            // A zero base duration can't scale calories.
            var zero = Session(new Progression(Start, 0, 10, null, null, null));
            zero.DurationMinutes = 0;
            zero.EstimatedCalories = 80;
            var c = zero.AsOf(Week(4));
            Assert.AreEqual(0, c.DurationMinutes);
            Assert.AreEqual(80m, c.EstimatedCalories);
        }

        [TestMethod]
        public void Rep_progression_needs_a_cap_above_the_base_and_a_rate()
        {
            var capBelow = Session(new Progression(Start, 1, 0, MaxReps: 6, null, null));
            capBelow.Reps = 8;
            Assert.AreEqual(8, capBelow.AsOf(Week(4)).Reps);

            var noRate = Session(new Progression(Start, 0, 0, MaxReps: 12, null, null));
            noRate.Reps = 8;
            Assert.AreEqual(8, noRate.AsOf(Week(4)).Reps);
        }

        [TestMethod]
        public void Planned_days()
        {
            var s = Session();
            Assert.IsTrue(s.IsPlannedOn(Start));
            Assert.IsFalse(s.IsPlannedOn(Start.AddDays(1)));
        }
    }
}
