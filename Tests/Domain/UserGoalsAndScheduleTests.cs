using Domain.Tracking;
using Domain.Types;

namespace Tests.Domain
{
    [TestClass]
    public class UserGoalsAndScheduleTests
    {
        [TestMethod]
        public void Get_and_set_round_trip_every_single_target()
        {
            var goals = new UserGoals();
            decimal value = 1;
            foreach (var target in UserGoals.Each)
            {
                goals.Set(target, value);
                Assert.AreEqual(value, goals.Get(target), target.ToString());
                value++;
            }

            Assert.AreEqual(1m, goals.CaloriesPerDay);
            Assert.AreEqual(4m, goals.FatGrams);
            Assert.AreEqual(5, goals.StepsPerDay);
            Assert.AreEqual(7, goals.ActiveMinutesPerWeek);
        }

        [TestMethod]
        public void Whole_number_targets_are_rounded()
        {
            var goals = new UserGoals();
            goals.Set(GoalTargets.Steps, 8999.6m);
            goals.Set(GoalTargets.ActiveMinutesPerDay, 29.4m);
            goals.Set(GoalTargets.ActiveMinutesPerWeek, 150.5m);

            Assert.AreEqual(9000, goals.StepsPerDay);
            Assert.AreEqual(29, goals.ActiveMinutesPerDay);
            Assert.AreEqual(150, goals.ActiveMinutesPerWeek); // banker's rounding
        }

        [TestMethod]
        [DataRow(GoalTargets.None)]
        [DataRow(GoalTargets.Calories | GoalTargets.Protein)]
        [DataRow(GoalTargets.All)]
        public void Get_and_set_reject_anything_but_a_single_target(GoalTargets target)
        {
            var goals = UserGoals.Default;
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => goals.Get(target));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => goals.Set(target, 1));
        }

        [TestMethod]
        public void Locks()
        {
            var goals = new UserGoals { LockedTargets = GoalTargets.Calories | GoalTargets.Steps };

            Assert.IsTrue(goals.IsLocked(GoalTargets.Calories));
            Assert.IsTrue(goals.IsLocked(GoalTargets.Calories | GoalTargets.Steps));
            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories | GoalTargets.Fat));
            Assert.IsFalse(goals.IsLocked(GoalTargets.None));
        }

        [TestMethod]
        public void Clone_is_independent()
        {
            var goals = UserGoals.Default;
            var clone = goals.Clone();
            clone.CaloriesPerDay = 1500;

            Assert.AreEqual(2100m, goals.CaloriesPerDay);
            Assert.AreEqual(1500m, clone.CaloriesPerDay);
            Assert.AreEqual(goals.StepsPerDay, clone.StepsPerDay);
        }

        [TestMethod]
        public void For_day_copies_the_targets_on_the_date_only()
        {
            var day = UserGoals.Default.ForDay(new DateTime(2026, 3, 4, 15, 30, 0));

            Assert.AreEqual(new DateTime(2026, 3, 4), day.Date);
            Assert.AreEqual(2100m, day.CalorieTarget);
            Assert.AreEqual(140m, day.ProteinGrams);
            Assert.AreEqual(9000, day.Steps);
            Assert.AreEqual(45, day.ActiveMinutes);
        }

        [TestMethod]
        public void Weekly_schedule_without_targets_has_no_goals()
        {
            var schedule = new WeeklySchedule("Empty");

            Assert.AreEqual(0, schedule.DailyGoals.Count);
            Assert.IsNull(schedule.Description);
            Assert.IsNull(schedule.GetDailyGoal(new DateTime(2026, 1, 5)));
        }

        [TestMethod]
        public void Weekly_schedule_maps_targets_from_sunday_and_ignores_extras()
        {
            var schedule = new WeeklySchedule("Week", "desc", new decimal[] { 1800, 2000, 2100, 2200, 2300, 2400, 2500, 9999 });

            Assert.AreEqual(7, schedule.DailyGoals.Count);
            Assert.AreEqual(1800m, schedule.DailyGoals[DayOfWeek.Sunday]);
            Assert.AreEqual(2500m, schedule.DailyGoals[DayOfWeek.Saturday]);

            var monday = new DateTime(2026, 1, 5);
            var goal = schedule.GetDailyGoal(monday);
            Assert.IsNotNull(goal);
            Assert.AreEqual(2000m, goal.CalorieTarget);
            Assert.AreEqual(monday, goal.Date);
        }

        [TestMethod]
        public void Weekly_schedule_with_fewer_targets_has_gaps()
        {
            var schedule = new WeeklySchedule("Short", null, new decimal[] { 1800, 2000 });

            Assert.IsNotNull(schedule.GetDailyGoal(new DateTime(2026, 1, 4))); // Sunday
            Assert.IsNull(schedule.GetDailyGoal(new DateTime(2026, 1, 6)));    // Tuesday
        }

        private static MicronutrientAmounts Of(params (Micronutrient, decimal)[] values) =>
            MicronutrientAmounts.From(values.Select(x => new KeyValuePair<Micronutrient, decimal>(x.Item1, x.Item2)));

        [TestMethod]
        public void Micronutrient_amounts_reject_negative_values()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => Of((Micronutrient.Iron, -1)));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => MicronutrientAmounts.Empty.With(Micronutrient.Iron, -0.1m));
            Assert.AreSame(MicronutrientAmounts.Empty, Of());
        }

        [TestMethod]
        public void Micronutrient_amounts_operators_handle_null_and_empty()
        {
            var iron = Of((Micronutrient.Iron, 2));

            Assert.AreSame(iron, iron + null);
            Assert.AreSame(iron, null + iron);
            Assert.AreSame(iron, iron + MicronutrientAmounts.Empty);
            Assert.IsTrue(((MicronutrientAmounts?)null + null).IsEmpty);
            Assert.AreSame(MicronutrientAmounts.Empty, (MicronutrientAmounts?)null * 3);
            Assert.AreSame(MicronutrientAmounts.Empty, MicronutrientAmounts.Empty * 3);
        }

        [TestMethod]
        public void Micronutrient_amounts_equality_and_hash()
        {
            var a = Of((Micronutrient.Iron, 2), (Micronutrient.Zinc, 1));
            var same = Of((Micronutrient.Zinc, 1), (Micronutrient.Iron, 2));

            Assert.IsTrue(a.Equals(same));
            Assert.IsTrue(a.Equals((object)same));
            Assert.AreEqual(a.GetHashCode(), same.GetHashCode());
            Assert.AreEqual(MicronutrientAmounts.Empty.GetHashCode(), Of().GetHashCode());

            Assert.IsFalse(a.Equals(null));
            Assert.IsFalse(a.Equals((object)"iron"));
            Assert.IsFalse(a.Equals(Of((Micronutrient.Iron, 2))));                             // different count
            Assert.IsFalse(a.Equals(Of((Micronutrient.Iron, 2), (Micronutrient.Calcium, 1)))); // different key
            Assert.IsFalse(a.Equals(Of((Micronutrient.Iron, 3), (Micronutrient.Zinc, 1))));    // different value
            Assert.IsTrue(a.Has(Micronutrient.Iron));
            Assert.IsFalse(a.Has(Micronutrient.Calcium));
        }
    }
}
