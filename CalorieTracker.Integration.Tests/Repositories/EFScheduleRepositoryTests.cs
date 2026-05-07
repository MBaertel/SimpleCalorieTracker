using CalorieTracker.Domain.Tracking;
using CalorieTracker.Infrastructure.Services.Repositories.EF;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests.Repositories;

[TestFixture]
public class EFScheduleRepositoryTests : IntegrationTestBase
{
    private EFScheduleRepository _sut = null!;

    [SetUp]
    public override async Task SetUpAsync()
    {
        await base.SetUpAsync();
        _sut = new EFScheduleRepository(Db);
    }

    [Test]
    public async Task SaveScheduleAsync_ThenGetActive_ReturnsSavedSchedule()
    {
        var schedule = new WeeklySchedule("Standard", targets: [2000, 2000, 2000, 2000, 2000, 2200, 2200]);

        await _sut.SaveScheduleAsync(schedule);

        var result = await _sut.GetActiveScheduleAsync();
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Standard"));
        Assert.That(result.DailyGoals, Has.Count.EqualTo(7));
    }

    [Test]
    public async Task GetActiveScheduleAsync_NoSchedule_ReturnsNull()
    {
        var result = await _sut.GetActiveScheduleAsync();
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task SaveScheduleAsync_Update_OverwritesDailyGoals()
    {
        var schedule = new WeeklySchedule("Plan A", targets: [1800, 1800, 1800, 1800, 1800, 2000, 2000]);
        await _sut.SaveScheduleAsync(schedule);

        // Change Sunday target
        schedule.DailyGoals[DayOfWeek.Sunday] = 2500m;
        await _sut.SaveScheduleAsync(schedule);

        var result = await _sut.GetActiveScheduleAsync();
        Assert.That(result!.DailyGoals[DayOfWeek.Sunday], Is.EqualTo(2500m));
    }

    [Test]
    public async Task GetActiveScheduleAsync_MultipleSaved_ReturnsLatest()
    {
        var first  = new WeeklySchedule("Old Plan");
        var second = new WeeklySchedule("New Plan", targets: [2000, 2000, 2000, 2000, 2000, 2200, 2200]);

        await _sut.SaveScheduleAsync(first);
        await _sut.SaveScheduleAsync(second);

        var result = await _sut.GetActiveScheduleAsync();
        Assert.That(result!.Name, Is.EqualTo("New Plan"));
    }

    [Test]
    public async Task GetDailyGoal_ForConfiguredDay_ReturnsGoal()
    {
        var schedule = new WeeklySchedule("Plan", targets: [1800, 1800, 1800, 2000, 1800, 1800, 1800]);
        await _sut.SaveScheduleAsync(schedule);

        var result = await _sut.GetActiveScheduleAsync();
        var goal   = result!.GetDailyGoal(new DateOnly(2026, 5, 7)); // Wednesday

        Assert.That(goal, Is.Not.Null);
        Assert.That(goal!.CalorieTarget, Is.EqualTo(1800m));
    }
}