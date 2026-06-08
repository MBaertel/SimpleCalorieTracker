using CalorieTracker.Domain.Tracking;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Domain;

[TestFixture]
public class WeeklyScheduleTests
{
    [Test]
    public void Constructor_WithTargets_MapsEachDayInOrder()
    {
        var targets  = new[] { 100m, 200m, 300m, 400m, 500m, 600m, 700m };
        var schedule = new WeeklySchedule("Test", targets: targets);

        Assert.That(schedule.DailyGoals[DayOfWeek.Sunday],    Is.EqualTo(100m));
        Assert.That(schedule.DailyGoals[DayOfWeek.Monday],    Is.EqualTo(200m));
        Assert.That(schedule.DailyGoals[DayOfWeek.Saturday],  Is.EqualTo(700m));
    }

    [Test]
    public void GetDailyGoal_WhenDayHasTarget_ReturnsGoalWithCorrectCalorieTarget()
    {
        var schedule = new WeeklySchedule("Test", targets: [100m, 2000m, 0m, 0m, 0m, 0m, 0m]);
        var monday   = new DateOnly(2026, 5, 4); // known Monday

        var goal = schedule.GetDailyGoal(monday);

        Assert.That(goal, Is.Not.Null);
        Assert.That(goal!.CalorieTarget, Is.EqualTo(2000m));
        Assert.That(goal.Date, Is.EqualTo(monday));
    }

    [Test]
    public void GetDailyGoal_WhenDayNotInSchedule_ReturnsNull()
    {
        var schedule = new WeeklySchedule("Test");
        var result   = schedule.GetDailyGoal(DateOnly.FromDateTime(DateTime.Today));

        Assert.That(result, Is.Null);
    }

    [Test]
    public void Constructor_WithNoTargets_HasEmptyDailyGoals()
    {
        var schedule = new WeeklySchedule("Empty");

        Assert.That(schedule.DailyGoals, Is.Empty);
    }

    [Test]
    public void Constructor_WithFewerThanSevenTargets_MapsOnlyProvidedDays()
    {
        // Loop must stop at arr.Length, not run one index past it.
        // Kills: '<' -> '<=' (would read arr[3] -> IndexOutOfRange)
        //        '&&' -> '||' (i <= 6 stays true, would read arr[3] -> IndexOutOfRange)
        var schedule = new WeeklySchedule("Partial", targets: [100m, 200m, 300m]);

        Assert.Multiple(() =>
        {
            Assert.That(schedule.DailyGoals, Has.Count.EqualTo(3));
            Assert.That(schedule.DailyGoals[DayOfWeek.Sunday],  Is.EqualTo(100m));
            Assert.That(schedule.DailyGoals[DayOfWeek.Monday],  Is.EqualTo(200m));
            Assert.That(schedule.DailyGoals[DayOfWeek.Tuesday], Is.EqualTo(300m));
            Assert.That(schedule.DailyGoals.ContainsKey(DayOfWeek.Wednesday), Is.False);
        });
    }

    [Test]
    public void Constructor_WithMoreThanSevenTargets_KeepsOnlyTheFirstSeven()
    {
        // Upper bound is inclusive of index 6 (Saturday) and excludes everything beyond.
        // Kills: '&&' -> '||' (would keep adding indices 7, 8 as undefined DayOfWeek values)
        var schedule = new WeeklySchedule("Overflow",
            targets: [10m, 20m, 30m, 40m, 50m, 60m, 70m, 80m, 90m]);

        Assert.Multiple(() =>
        {
            Assert.That(schedule.DailyGoals, Has.Count.EqualTo(7));
            Assert.That(schedule.DailyGoals[DayOfWeek.Saturday], Is.EqualTo(70m));
            Assert.That(schedule.DailyGoals.ContainsKey((DayOfWeek)7), Is.False);
        });
    }
}