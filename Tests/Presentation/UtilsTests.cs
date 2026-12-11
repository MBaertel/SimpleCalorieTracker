using Domain.Tracking;
using Presentation.Charts;
using Presentation.Utils;
using Presentation.ViewModels;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Tests.Presentation
{
    [TestClass]
    public class FormatTests : UiTest
    {
        [TestMethod]
        public void Numbers_are_rounded_and_grouped()
        {
            Assert.AreEqual("2,180", Format.Number(2179.6m));
            Assert.AreEqual("2,180", Format.Number(2179.6));
            Assert.AreEqual("72.5", Format.OneDecimal(72.5m));
            Assert.AreEqual("+1.6", Format.SignedOneDecimal(1.6m));
            Assert.AreEqual("−1.6", Format.SignedOneDecimal(-1.6m));
            Assert.AreEqual("+0.0", Format.SignedOneDecimal(0));
        }

        [TestMethod]
        public void Smart_precision_follows_the_size()
        {
            Assert.AreEqual("2,180", Format.Smart(2180.4m));
            Assert.AreEqual("15", Format.Smart(15m));
            Assert.AreEqual("15.5", Format.Smart(15.54m));
            Assert.AreEqual("4.1", Format.Smart(4.1m));
            Assert.AreEqual("0.45", Format.Smart(0.454m));
            Assert.AreEqual("-120", Format.Smart(-120m));
        }

        [TestMethod]
        public void Input_values_round_trip_without_grouping()
        {
            Assert.AreEqual("1234.5", Format.Input(1234.5m));
            Assert.AreEqual(string.Empty, Format.Input((decimal?)null));
            Assert.AreEqual("42", Format.Input(42));
            Assert.AreEqual(string.Empty, Format.Input((int?)null));
        }

        [TestMethod]
        public void Dates_are_written_for_people()
        {
            var day = new DateTime(2026, 11, 28, 14, 5, 0);
            Assert.AreEqual("Saturday, November 28", Format.LongDate(day));
            Assert.AreEqual("28 Nov", Format.ShortDate(day));
            // Linux (ICU) puts a narrow no-break space (U+202F) before "PM", Windows a plain space; both are right.
            Assert.AreEqual("2:05 PM", Format.Time(day).Replace(' ', ' '));
            var today = day.Date;
            Assert.AreEqual("Today", Format.RelativeDay(day, today));
            Assert.AreEqual("Yesterday", Format.RelativeDay(today.AddDays(-1).AddHours(23), today));
            Assert.AreEqual("Wednesday", Format.RelativeDay(today.AddDays(-3), today));
        }
    }

    [TestClass]
    public class ParseTests : UiTest
    {
        [TestMethod]
        public void Accepts_both_decimal_separators()
        {
            Assert.AreEqual(1.5m, Parse.Decimal("1.5"));
            Assert.AreEqual(1.5m, Parse.Decimal(" 1,5 "));
            Assert.AreEqual(1234m, Parse.Decimal("1,234"));
            Assert.IsNull(Parse.Decimal("abc"));
            Assert.IsNull(Parse.Decimal("   "));
            Assert.IsNull(Parse.Decimal(null));
        }

        [TestMethod]
        public void A_misplaced_group_separator_is_read_as_the_decimal_point()
        {
            // English: "1,5" isn't 15 and "1,234.5" is still grouping.
            Assert.AreEqual(1234.5m, Parse.Decimal("1,234.5"));
            Assert.AreEqual(12345678m, Parse.Decimal("12,345,678"));
            Assert.AreEqual(-1.5m, Parse.Decimal("-1,5"));
            Assert.IsNull(Parse.Decimal("1.2.3"));

            // German: "72.5" is 72.5 kg, not 725; "1.234,5" is still grouping.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.AreEqual(72.5m, Parse.Decimal("72.5"));
            Assert.AreEqual(72.5m, Parse.Decimal("72,5"));
            Assert.AreEqual(1234.5m, Parse.Decimal("1.234,5"));
            Assert.AreEqual(1234m, Parse.Decimal("1.234"));
        }

        [TestMethod]
        public void Range_checks()
        {
            Assert.IsNull(Parse.PositiveDecimal("0"));
            Assert.AreEqual(0.1m, Parse.PositiveDecimal("0.1"));
            Assert.AreEqual(0m, Parse.NonNegativeDecimal("0"));
            Assert.IsNull(Parse.NonNegativeDecimal("-1"));
            Assert.AreEqual(12, Parse.PositiveInt("12"));
            Assert.IsNull(Parse.PositiveInt("12.5"));
            Assert.IsNull(Parse.PositiveInt("0"));
            Assert.IsNull(Parse.PositiveInt("99999999999"));
            Assert.AreEqual(0, Parse.NonNegativeInt("0"));
            Assert.IsNull(Parse.NonNegativeInt("-3"));
            Assert.IsNull(Parse.NonNegativeInt("2.5"));
        }
    }

    [TestClass]
    public class CommandTests
    {
        [TestMethod]
        public void Relay_command_runs_and_asks_can_execute()
        {
            var runs = 0;
            object? seen = null;
            var allowed = false;
            var plain = new RelayCommand(() => runs++, () => allowed);
            var withParameter = new RelayCommand(x => seen = x);
            var raised = 0;
            plain.CanExecuteChanged += (_, _) => raised++;

            Assert.IsFalse(plain.CanExecute(null));
            allowed = true;
            plain.RaiseCanExecuteChanged();
            plain.Execute(null);
            withParameter.Execute("x");

            Assert.IsTrue(plain.CanExecute(null));
            Assert.IsTrue(withParameter.CanExecute(null));
            Assert.AreEqual(1, runs);
            Assert.AreEqual("x", seen);
            Assert.AreEqual(1, raised);
        }

        [TestMethod]
        public async Task Async_command_blocks_while_running()
        {
            var gate = new TaskCompletionSource();
            var runs = 0;
            var command = new AsyncRelayCommand(async () => { runs++; await gate.Task; });

            var first = command.ExecuteAsync();
            Assert.IsFalse(command.CanExecute(null));
            await command.ExecuteAsync(); // ignored while running
            gate.SetResult();
            await first;

            Assert.AreEqual(1, runs);
            Assert.IsTrue(command.CanExecute(null));
        }

        [TestMethod]
        public async Task Async_command_respects_can_execute_and_reports_failures()
        {
            var command = new AsyncRelayCommand(x => Task.CompletedTask, x => x is string);
            Assert.IsFalse(command.CanExecute(1));
            Assert.IsTrue(command.CanExecute("ok"));

            var failing = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => failing.ExecuteAsync());
            // From the UI the failure is logged, not thrown, and the command can run again.
            failing.Execute(null);
            Assert.IsTrue(failing.CanExecute(null));
        }

        [TestMethod]
        public void Unavailable_command_never_runs()
        {
            var command = UnavailableCommand.Instance;
            command.CanExecuteChanged += (_, _) => { };
            command.CanExecuteChanged -= (_, _) => { };
            command.Execute(null);
            Assert.IsFalse(command.CanExecute(null));
        }
    }

    [TestClass]
    public class ItemTests : UiTest
    {
        [TestMethod]
        public void Meter_shows_progress_against_a_target()
        {
            var meter = MeterItem.Of(70, 140, "g");
            Assert.AreEqual("70", meter.Value);
            Assert.AreEqual(" / 140 g", meter.Target);
            Assert.AreEqual(0.5, meter.Progress, 0.0001);
            Assert.AreEqual(1, MeterItem.Of(300, 140, "g").Progress);
            Assert.AreEqual(" g", MeterItem.Of(70, null, "g").Target);
            Assert.AreEqual(0, MeterItem.Of(70, 0, "g").Progress);
            Assert.AreEqual(" / N/A g", MeterItem.WithoutTarget(62, "g").Target);
        }

        [TestMethod]
        public void Simple_items_expose_derived_state()
        {
            var entry = new EntryItem("Run", "", "300", EntryKind.Exercise, false, new ExcersizeEntry { Name = "Run", CaloriesBurned = 300 });
            Assert.IsTrue(entry.IsExercise);
            var session = new PlannedSessionItem(new PlannedExercise(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday }), "Squat", "", false, false);
            Assert.IsTrue(session.IsOpen);
            Assert.AreEqual("Meal", new ConsumableItem(Guid.NewGuid(), "Stew", true, "", "", "", 0, 0, 0, false).BadgeText);
            Assert.AreEqual("Food", new ConsumableItem(Guid.NewGuid(), "Oats", false, "", "", "", 0, 0, 0, false).BadgeText);
            Assert.AreEqual(BarState.Pending, new ChartBar(1, BarState.Pending).State);
        }

        [TestMethod]
        public void Collections_can_be_replaced_in_place()
        {
            var items = new ObservableCollection<int> { 1, 2 };
            items.Replace(new[] { 3, 4, 5 });
            items.AddRange(new[] { 6 });
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6 }, items.ToList());
        }
    }
}
