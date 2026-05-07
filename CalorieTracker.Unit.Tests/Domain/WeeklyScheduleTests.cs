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
}