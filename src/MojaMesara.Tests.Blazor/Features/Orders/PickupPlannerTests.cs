using AwesomeAssertions;
using MojaMesara.Contracts.Shops;
using MojaMesara.UI.Features.Orders;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class PickupPlannerTests
{
    private static readonly IReadOnlyList<OpeningHoursDto> Hours = OrderUiData.Shop().OpeningHours;

    [Fact]
    public void OffersOnlyOpenDaysWithinTheNextSevenDays()
    {
        var days = PickupPlanner.Days(Hours, OrderUiData.MondayMorning);

        days.Select(d => d.Date).Should().Equal(new DateOnly(2026, 3, 2), new DateOnly(2026, 3, 4));
    }

    [Fact]
    public void SlotsRunEveryHalfHourFromOpeningUntilBeforeClosing()
    {
        var wednesday = PickupPlanner.Days(Hours, OrderUiData.MondayMorning)[1];

        wednesday.Slots.Select(s => s.Time).Should().Equal(
            new TimeOnly(9, 0), new TimeOnly(9, 30), new TimeOnly(10, 0), new TimeOnly(10, 30), new TimeOnly(11, 0), new TimeOnly(11, 30));
    }

    [Fact]
    public void TodayStartsTwoHoursFromNow()
    {
        // 07:00 in Belgrade: the first slot today is 09:00.
        var monday = PickupPlanner.Days(Hours, OrderUiData.MondayMorning)[0];

        monday.Slots[0].Time.Should().Be(new TimeOnly(9, 0));
        monday.Slots[0].Instant.Should().Be(new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void ADayWhoseSlotsHaveAllPassedIsLeftOut()
    {
        // Monday 15:00 UTC is 16:00 in Belgrade, after closing; next Monday is the eighth day, outside the horizon.
        var days = PickupPlanner.Days(Hours, new DateTimeOffset(2026, 3, 2, 15, 0, 0, TimeSpan.Zero));

        days.Select(d => d.Date).Should().Equal(new DateOnly(2026, 3, 4));
    }

    [Fact]
    public void SlotsAreConvertedToUtcWithTheSummerOffsetAfterTheSwitch()
    {
        // Wednesday 2026-04-01 is summer time: 09:00 in Belgrade is 07:00 UTC.
        var days = PickupPlanner.Days(Hours, new DateTimeOffset(2026, 3, 30, 12, 0, 0, TimeSpan.Zero));

        var wednesday = days.Single(d => d.Date == new DateOnly(2026, 4, 1));
        wednesday.Slots[0].Instant.Should().Be(new DateTimeOffset(2026, 4, 1, 7, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void TheMissingHourOfTheSpringSwitchIsNeverOffered()
    {
        // Sunday 2026-03-29: 02:00–02:59 does not exist in Belgrade.
        OpeningHoursDto[] nightShift = [new OpeningHoursDto { Day = DayOfWeek.Sunday, Opens = new TimeOnly(1, 0), Closes = new TimeOnly(4, 0) }];

        var sunday = PickupPlanner.Days(nightShift, new DateTimeOffset(2026, 3, 28, 12, 0, 0, TimeSpan.Zero)).Single();

        sunday.Slots.Select(s => s.Time).Should().Equal(new TimeOnly(1, 0), new TimeOnly(1, 30), new TimeOnly(3, 0), new TimeOnly(3, 30));
        sunday.Slots.Select(s => s.Instant.Hour).Should().Equal(0, 0, 1, 1);
    }

    [Fact]
    public void AShopWithoutHoursOffersNothing()
    {
        PickupPlanner.Days([], OrderUiData.MondayMorning).Should().BeEmpty();
    }
}
