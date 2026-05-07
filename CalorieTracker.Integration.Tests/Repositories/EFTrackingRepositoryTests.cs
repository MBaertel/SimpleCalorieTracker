using CalorieTracker.Domain.Tracking;
using CalorieTracker.Infrastructure.Services.Repositories.EF;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests.Repositories;

[TestFixture]
public class EFTrackingRepositoryTests : IntegrationTestBase
{
    private EFTrackingRepository _sut = null!;

    [SetUp]
    public override async Task SetUpAsync()
    {
        await base.SetUpAsync();
        _sut = new EFTrackingRepository(Db);
    }

    private static DateTime At(DateOnly date, int hour = 10) =>
        date.ToDateTime(new TimeOnly(hour, 0), DateTimeKind.Utc);

    // ── IntakeEntry ───────────────────────────────────────────────────────────

    [Test]
    public async Task AddIntakeAsync_ThenGetForDate_ReturnsEntry()
    {
        var date  = new DateOnly(2026, 5, 7);
        var entry = new IntakeEntry
        {
            ConsumableId = Guid.NewGuid(),
            AmountGrams  = 150m,
            Timestamp    = At(date),
        };

        await _sut.AddIntakeAsync(entry);

        var results = await _sut.GetIntakeForDateAsync(date);
        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].AmountGrams, Is.EqualTo(150m));
    }

    [Test]
    public async Task GetIntakeForDateAsync_FiltersToDate()
    {
        var day1 = new DateOnly(2026, 5, 7);
        var day2 = new DateOnly(2026, 5, 8);

        await _sut.AddIntakeAsync(new IntakeEntry { Timestamp = At(day1), AmountGrams = 100m });
        await _sut.AddIntakeAsync(new IntakeEntry { Timestamp = At(day2), AmountGrams = 200m });

        var results = await _sut.GetIntakeForDateAsync(day1);

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].AmountGrams, Is.EqualTo(100m));
    }

    // ── ExerciseEntry ─────────────────────────────────────────────────────────

    [Test]
    public async Task AddExerciseAsync_ThenGetForDate_ReturnsEntry()
    {
        var date  = new DateOnly(2026, 5, 7);
        var entry = new ExerciseEntry { CaloriesBurned = 350m, Timestamp = At(date) };

        await _sut.AddExerciseAsync(entry);

        var results = await _sut.GetExerciseForDateAsync(date);
        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].CaloriesBurned, Is.EqualTo(350m));
    }

    [Test]
    public async Task GetExerciseForDateAsync_EmptyDate_ReturnsEmpty()
    {
        var results = await _sut.GetExerciseForDateAsync(new DateOnly(2026, 1, 1));
        Assert.That(results, Is.Empty);
    }

    // ── WeightEntry ───────────────────────────────────────────────────────────

    [Test]
    public async Task AddWeightAsync_ThenGetHistory_ReturnsEntries()
    {
        var from = new DateOnly(2026, 5, 1);
        var to   = new DateOnly(2026, 5, 31);

        await _sut.AddWeightAsync(new WeightEntry { WeightKg = 80m, Timestamp = At(from, 8) });
        await _sut.AddWeightAsync(new WeightEntry { WeightKg = 79.5m, Timestamp = At(to, 8) });

        var history = await _sut.GetWeightHistoryAsync(from, to);
        Assert.That(history, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task GetWeightHistoryAsync_OutsideRange_ExcludesEntries()
    {
        var may    = new DateOnly(2026, 5, 15);
        var june   = new DateOnly(2026, 6, 15);

        await _sut.AddWeightAsync(new WeightEntry { WeightKg = 80m, Timestamp = At(may, 8) });

        var history = await _sut.GetWeightHistoryAsync(june, june);
        Assert.That(history, Is.Empty);
    }
}