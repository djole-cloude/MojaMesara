using AwesomeAssertions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Domain.Common;

namespace MojaMesara.Tests.Unit.Domain.Orders;

/// <summary>
/// The pickup-slot rule in business time: slots are UTC instants, opening hours are Belgrade wall-clock values.
/// Europe switched to summer time on 2026-03-29 and back on 2026-10-25; the tests assert the Belgrade offsets
/// first, so a wrong date fails loudly instead of testing nothing.
/// </summary>
[Trait("Category", "Unit")]
public sealed class PickupSlotRuleTests
{
    private static readonly IReadOnlyList<DailyOpeningHours> Hours =
    [
        DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0)),
        DailyOpeningHours.Open(DayOfWeek.Saturday, new TimeOnly(7, 0), new TimeOnly(13, 0)),
        DailyOpeningHours.Open(DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
        DailyOpeningHours.Closed(DayOfWeek.Tuesday),
    ];

    private static readonly IReadOnlyList<DailyOpeningHours> AllDay =
        [.. Enum.GetValues<DayOfWeek>().Select(day => DailyOpeningHours.Open(day, new TimeOnly(0, 0), new TimeOnly(23, 59)))];

    private readonly FakeTimeProvider _time = new(Utc(2026, 3, 2, 6, 0));

    [Fact]
    public void TheDaylightSavingDatesUsedHereAreTheRealSwitches()
    {
        BusinessTimeZone.Belgrade.GetUtcOffset(Utc(2026, 3, 29, 0, 59)).Should().Be(TimeSpan.FromHours(1));
        BusinessTimeZone.Belgrade.GetUtcOffset(Utc(2026, 3, 29, 1, 0)).Should().Be(TimeSpan.FromHours(2));
        BusinessTimeZone.Belgrade.GetUtcOffset(Utc(2026, 10, 25, 0, 59)).Should().Be(TimeSpan.FromHours(2));
        BusinessTimeZone.Belgrade.GetUtcOffset(Utc(2026, 10, 25, 1, 0)).Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public void ASlotInsideTheHoursAndTwoHoursAheadIsValid()
    {
        // Monday 2026-03-02 10:00 UTC is 11:00 in Belgrade (winter time).
        PickupSlotRule.Check(Utc(2026, 3, 2, 10, 0), _time.GetUtcNow(), Hours).Should().BeNull();
    }

    [Fact]
    public void LessThanTwoHoursAheadIsRejected()
    {
        PickupSlotRule.Check(_time.GetUtcNow().AddMinutes(119), _time.GetUtcNow(), Hours).Should().Contain("najmanje 2 sata");
        PickupSlotRule.Check(_time.GetUtcNow().AddHours(2), _time.GetUtcNow(), Hours).Should().BeNull();
    }

    [Fact]
    public void AClosedDayIsRejected()
    {
        // Tuesday 2026-03-03 10:00 UTC.
        PickupSlotRule.Check(Utc(2026, 3, 3, 10, 0), _time.GetUtcNow(), Hours).Should().Be("Mesara tog dana ne radi.");
    }

    [Fact]
    public void ADayWithoutHoursIsRejected()
    {
        // Wednesday has no entry at all.
        PickupSlotRule.Check(Utc(2026, 3, 4, 10, 0), _time.GetUtcNow(), Hours).Should().Be("Mesara tog dana ne radi.");
    }

    [Fact]
    public void OpeningTimeIsIncludedAndClosingTimeIsNot()
    {
        var time = new FakeTimeProvider(Utc(2026, 3, 1, 12, 0));

        // Monday 08:00 Belgrade = 07:00 UTC in winter; 16:00 Belgrade = 15:00 UTC.
        PickupSlotRule.Check(Utc(2026, 3, 2, 7, 0), time.GetUtcNow(), Hours).Should().BeNull();
        PickupSlotRule.Check(Utc(2026, 3, 2, 6, 59), time.GetUtcNow(), Hours).Should().Contain("od 08:00 do 16:00");
        PickupSlotRule.Check(Utc(2026, 3, 2, 14, 59), time.GetUtcNow(), Hours).Should().BeNull();
        PickupSlotRule.Check(Utc(2026, 3, 2, 15, 0), time.GetUtcNow(), Hours).Should().Contain("od 08:00 do 16:00");
    }

    [Fact]
    public void OnlyTheNextSevenBelgradeDaysAreOffered()
    {
        // Now: Monday 2026-03-02 07:00 Belgrade. The seventh day is Sunday 2026-03-08; Monday 03-09 is too far.
        PickupSlotRule.Check(Utc(2026, 3, 8, 8, 0), _time.GetUtcNow(), Hours).Should().BeNull();
        PickupSlotRule.Check(Utc(2026, 3, 9, 8, 0), _time.GetUtcNow(), Hours).Should().Contain("7 dana");
    }

    [Fact]
    public void TheSameUtcTimeOnMondaysAroundTheSpringSwitchIsADifferentBelgradeHour()
    {
        var time = new FakeTimeProvider(Utc(2026, 3, 22, 12, 0));

        // 06:30 UTC: Monday 03-23 is 07:30 CET (before opening), Monday 03-30 is 08:30 CEST (open). Each is
        // checked from the day before, inside the seven-day horizon.
        PickupSlotRule.Check(Utc(2026, 3, 23, 6, 30), time.GetUtcNow(), Hours).Should().Contain("od 08:00");
        time.SetUtcNow(Utc(2026, 3, 29, 12, 0));
        PickupSlotRule.Check(Utc(2026, 3, 30, 6, 30), time.GetUtcNow(), Hours).Should().BeNull();
    }

    [Fact]
    public void OnTheSpringSwitchSundayTheOpeningHourIsSixUtc()
    {
        var time = new FakeTimeProvider(Utc(2026, 3, 28, 12, 0));

        // Sunday 2026-03-29 is summer time from 01:00 UTC: 08:00 Belgrade = 06:00 UTC, 12:00 Belgrade = 10:00 UTC.
        PickupSlotRule.Check(Utc(2026, 3, 29, 5, 59), time.GetUtcNow(), Hours).Should().Contain("od 08:00 do 12:00");
        PickupSlotRule.Check(Utc(2026, 3, 29, 6, 0), time.GetUtcNow(), Hours).Should().BeNull();
        PickupSlotRule.Check(Utc(2026, 3, 29, 10, 0), time.GetUtcNow(), Hours).Should().Contain("od 08:00 do 12:00");
    }

    [Fact]
    public void OnTheAutumnSwitchSundayTheOpeningHourIsSevenUtc()
    {
        var time = new FakeTimeProvider(Utc(2026, 10, 24, 12, 0));

        // Sunday 2026-10-25 is winter time from 01:00 UTC: 08:00 Belgrade = 07:00 UTC.
        PickupSlotRule.Check(Utc(2026, 10, 25, 6, 59), time.GetUtcNow(), Hours).Should().Contain("od 08:00");
        PickupSlotRule.Check(Utc(2026, 10, 25, 7, 0), time.GetUtcNow(), Hours).Should().BeNull();
    }

    [Fact]
    public void TheLeadTimeCountsRealHoursAcrossTheSwitchNotWallClockHours()
    {
        // 00:30 UTC on 2026-03-29 is 01:30 CET; 02:29 UTC is 04:29 CEST, three wall-clock hours later but only
        // 1h59m of real time, so it is still too early.
        var time = new FakeTimeProvider(Utc(2026, 3, 29, 0, 30));

        PickupSlotRule.Check(Utc(2026, 3, 29, 2, 29), time.GetUtcNow(), AllDay).Should().Contain("najmanje 2 sata");
        PickupSlotRule.Check(Utc(2026, 3, 29, 2, 30), time.GetUtcNow(), AllDay).Should().BeNull();
    }

    [Fact]
    public void TheBelgradeDayDecidesTheWeekdayNotTheUtcDay()
    {
        var time = new FakeTimeProvider(Utc(2026, 3, 2, 12, 0));

        // Saturday 2026-03-07 23:30 UTC is already Sunday 00:30 in Belgrade, before Sunday's 08:00 opening; and the
        // Saturday hours (until 13:00) must not be applied to it.
        PickupSlotRule.Check(Utc(2026, 3, 7, 23, 30), time.GetUtcNow(), AllDay.Where(h => h.Day != DayOfWeek.Sunday).Append(DailyOpeningHours.Closed(DayOfWeek.Sunday)))
            .Should().Be("Mesara tog dana ne radi.");
    }

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);
}
