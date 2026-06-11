using AutoFixture;
using CalorieTracker.Application.Goals;
using CalorieTracker.Application.Preferences;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using NSubstitute;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Application;

[TestFixture]
public class GoalServiceTests : UnitTestBase
{
    private IScheduleRepository _schedules   = null!;
    private IPreferenceManager  _preferences = null!;
    private GoalService         _sut         = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _schedules   = AutoSubstitute.Freeze<IScheduleRepository>();
        _preferences = AutoSubstitute.Freeze<IPreferenceManager>();
        _sut         = AutoSubstitute.Create<GoalService>();
    }

    [Test]
    public async Task GetGoalForDateAsync_ScheduleHasGoal_ReturnsGoal()
    {
        var date     = new DateOnly(2026, 5, 7); // Wednesday
        var scheduleId = Guid.NewGuid();
        var schedule   = new WeeklySchedule("Diet", targets: [1800, 1800, 1800, 2000, 1800, 1800, 1800]);
        _preferences.GetActiveScheduleId().Returns(scheduleId);
        _schedules.GetSchedule(scheduleId).Returns(schedule);

        var goal = await _sut.GetGoalForDateAsync(date);

        Assert.That(goal, Is.Not.Null);
        Assert.That(goal!.CalorieTarget, Is.EqualTo(1800m));
        Assert.That(goal.Date, Is.EqualTo(date));
    }

    [Test]
    public async Task GetGoalForDateAsync_NoActiveSchedule_ReturnsNull()
    {
        _preferences.GetActiveScheduleId().Returns((Guid?)null);

        var goal = await _sut.GetGoalForDateAsync(new DateOnly(2026, 5, 7));

        Assert.That(goal, Is.Null);
    }

    [Test]
    public async Task GetGoalForDateAsync_ScheduleMissingDay_ReturnsNull()
    {
        var scheduleId = Guid.NewGuid();
        var schedule   = new WeeklySchedule("Sparse"); // no days configured
        _preferences.GetActiveScheduleId().Returns(scheduleId);
        _schedules.GetSchedule(scheduleId).Returns(schedule);

        var goal = await _sut.GetGoalForDateAsync(new DateOnly(2026, 5, 7));

        Assert.That(goal, Is.Null);
    }

    [Test]
    public async Task SaveScheduleAsync_DelegatesToRepository()
    {
        var schedule = new WeeklySchedule("Plan");

        await _sut.SaveScheduleAsync(schedule);

        await _schedules.Received(1).SaveScheduleAsync(schedule, default);
    }
}