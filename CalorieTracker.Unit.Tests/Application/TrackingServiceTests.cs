using AutoFixture;
using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Domain.Types;
using NSubstitute;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Application;

[TestFixture]
public class TrackingServiceTests : UnitTestBase
{
    private ITrackingRepository   _tracking    = null!;
    private IConsumableRepository _consumables = null!;
    private IScheduleRepository   _schedules   = null!;
    private IEventBus             _eventBus    = null!;
    private TrackingService       _sut         = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _tracking    = AutoSubstitute.Freeze<ITrackingRepository>();
        _consumables = AutoSubstitute.Freeze<IConsumableRepository>();
        _schedules   = AutoSubstitute.Freeze<IScheduleRepository>();
        _eventBus    = AutoSubstitute.Freeze<IEventBus>();
        _sut         = AutoSubstitute.Create<TrackingService>();
    }

    // ── LogIntakeAsync ────────────────────────────────────────────────────────

    [Test]
    public async Task LogIntakeAsync_PersistsEntry_AndPublishesEvent()
    {
        var consumableId = Guid.NewGuid();
        var food = new Food(consumableId, "Chicken", null,
                            new Nutrition(165, 31, 0, 3.6m, 0, 0.07m, 0));
        _consumables.GetByIdAsync(consumableId, default).Returns(food);

        await _sut.LogIntakeAsync(new LogIntakeCommand(200m, ConsumableId: consumableId));

        await _tracking.Received(1).AddIntakeAsync(
            Arg.Is<IntakeEntry>(e =>
                e.ConsumableId == consumableId &&
                e.AmountGrams  == 200m),
            default);
        await _eventBus.Received(1).PublishAsync(Arg.Any<IntakeLogged>(), default);
    }

    [Test]
    public async Task LogIntakeAsync_ExplicitTimestamp_IsPreserved()
    {
        var at = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        _consumables.GetByIdAsync(Arg.Any<Guid>(), default).Returns((Consumable?)null);

        await _sut.LogIntakeAsync(new LogIntakeCommand(100m, ConsumableId: Guid.NewGuid(), Timestamp: at));

        await _tracking.Received(1).AddIntakeAsync(
            Arg.Is<IntakeEntry>(e => e.Timestamp == at), default);
    }

    [Test]
    public async Task LogIntakeAsync_UnknownConsumable_StillPersists_WithNullCalories()
    {
        _consumables.GetByIdAsync(Arg.Any<Guid>(), default).Returns((Consumable?)null);

        await _sut.LogIntakeAsync(new LogIntakeCommand(150m, ConsumableId: Guid.NewGuid()));

        await _tracking.Received(1).AddIntakeAsync(
            Arg.Is<IntakeEntry>(e => e.CaloriesConsumed == null), default);
    }

    // ── LogExerciseAsync ──────────────────────────────────────────────────────

    [Test]
    public async Task LogExerciseAsync_PersistsEntry_AndPublishesEvent()
    {
        await _sut.LogExerciseAsync(new LogExerciseCommand(300m, "Running"));

        await _tracking.Received(1).AddExerciseAsync(
            Arg.Is<ExerciseEntry>(e => e.CaloriesBurned == 300m && e.Note == "Running"),
            default);
        await _eventBus.Received(1).PublishAsync(Arg.Any<ExerciseLogged>(), default);
    }

    // ── LogWeightAsync ────────────────────────────────────────────────────────

    [Test]
    public async Task LogWeightAsync_PersistsEntry_AndPublishesEvent()
    {
        await _sut.LogWeightAsync(new LogWeightCommand(75.5m));

        await _tracking.Received(1).AddWeightAsync(
            Arg.Is<WeightEntry>(e => e.WeightKg == 75.5m), default);
        await _eventBus.Received(1).PublishAsync(Arg.Any<WeightLogged>(), default);
    }

    // ── GetDailySummaryAsync ──────────────────────────────────────────────────

    [Test]
    public async Task GetDailySummaryAsync_AggregatesTotalIntake()
    {
        var date  = new DateOnly(2026, 5, 7);
        var foodId = Guid.NewGuid();
        var food  = new Food(foodId, "Oats", null,
                             new Nutrition(389, 17, 66, 7, 1, 0.005m, 11));

        _tracking.GetIntakeForDateAsync(date, default).Returns(new List<IntakeEntry>
        {
            new() { ConsumableId = foodId, AmountGrams = 100m, Timestamp = date.ToDateTime(TimeOnly.MinValue) },
        });
        _tracking.GetExerciseForDateAsync(date, default).Returns(new List<ExerciseEntry>
        {
            new() { CaloriesBurned = 200m, Timestamp = date.ToDateTime(TimeOnly.MinValue) },
        });
        _schedules.GetActiveScheduleAsync(default).Returns((WeeklySchedule?)null);
        _consumables.GetByIdAsync(foodId, default).Returns(food);

        var summary = await _sut.GetDailySummaryAsync(new GetDailySummaryQuery(date));

        Assert.That(summary.TotalIntake.Calories, Is.EqualTo(389m));
        Assert.That(summary.CaloriesBurned, Is.EqualTo(200m));
        Assert.That(summary.NetCalories, Is.EqualTo(189m));
        Assert.That(summary.Entries, Has.Count.EqualTo(2));
        Assert.That(((IntakeEntry)summary.Entries[0]).ConsumableId, Is.EqualTo(foodId));
    }

    [Test]
    public async Task GetDailySummaryAsync_NoEntries_ReturnZeroTotals()
    {
        var date = new DateOnly(2026, 5, 7);
        _tracking.GetIntakeForDateAsync(date, default).Returns(new List<IntakeEntry>());
        _tracking.GetExerciseForDateAsync(date, default).Returns(new List<ExerciseEntry>());
        _schedules.GetActiveScheduleAsync(default).Returns((WeeklySchedule?)null);

        var summary = await _sut.GetDailySummaryAsync(new GetDailySummaryQuery(date));

        Assert.That(summary.TotalIntake.Calories, Is.EqualTo(0m));
        Assert.That(summary.CaloriesBurned, Is.EqualTo(0m));
        Assert.That(summary.Entries, Is.Empty);
    }

    [Test]
    public async Task GetDailySummaryAsync_WithGoal_AttachesGoal()
    {
        var date     = new DateOnly(2026, 5, 7); // Wednesday
        var schedule = new WeeklySchedule("Test", targets: [1800, 1800, 1800, 2000, 1800, 1800, 1800]);
        _tracking.GetIntakeForDateAsync(date, default).Returns(new List<IntakeEntry>());
        _tracking.GetExerciseForDateAsync(date, default).Returns(new List<ExerciseEntry>());
        _schedules.GetActiveScheduleAsync(default).Returns(schedule);

        var summary = await _sut.GetDailySummaryAsync(new GetDailySummaryQuery(date));

        Assert.That(summary.Goal, Is.Not.Null);
        Assert.That(summary.Goal!.CalorieTarget, Is.EqualTo(1800m));
    }
}