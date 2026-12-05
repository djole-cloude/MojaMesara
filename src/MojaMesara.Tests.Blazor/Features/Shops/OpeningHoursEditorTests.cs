using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Shops;
using MojaMesara.UI.Features.Shops.Components;

namespace MojaMesara.Tests.Blazor.Features.Shops;

[Trait("Category", "Blazor")]
public sealed class OpeningHoursEditorTests : UiTestContext
{
    private readonly List<OpeningHoursDto> _hours =
    [
        new() { Day = DayOfWeek.Sunday, IsClosed = true },
        new() { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) },
        new() { Day = DayOfWeek.Wednesday, IsClosed = true },
    ];

    [Fact]
    public void RendersOneRowPerDayMondayFirst()
    {
        var cut = RenderEditor();

        cut.FindAll("tbody tr").Select(row => row.GetAttribute("data-day")).Should().Equal("Monday", "Wednesday", "Sunday");
    }

    [Fact]
    public void ShowsSerbianDayNamesAndLegend()
    {
        var cut = RenderEditor();

        cut.Find("legend").TextContent.Should().Be("Radno vreme");
        cut.FindAll("tbody th").Select(th => th.TextContent).Should().Equal("Ponedeljak", "Sreda", "Nedelja");
    }

    [Fact]
    public void ClosedDayIsCheckedAndItsTimesAreDisabled()
    {
        var cut = RenderEditor();

        var sunday = cut.Find("tr[data-day=Sunday]");
        sunday.QuerySelector("input.closed")!.HasAttribute("checked").Should().BeTrue();
        sunday.QuerySelector("input.opens")!.HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void OpenDayShowsItsTimes()
    {
        var cut = RenderEditor();

        var monday = cut.Find("tr[data-day=Monday]");
        monday.QuerySelector("input.opens")!.GetAttribute("value").Should().Be("08:00");
        monday.QuerySelector("input.closes")!.GetAttribute("value").Should().Be("16:00");
        monday.QuerySelector("input.opens")!.HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task TickingClosedMarksTheDayClosed()
    {
        var cut = RenderEditor();

        await cut.InvokeAsync(() => cut.Find("tr[data-day=Monday] input.closed").Change(true));

        _hours.Single(h => h.Day == DayOfWeek.Monday).IsClosed.Should().BeTrue();
        cut.Find("tr[data-day=Monday] input.opens").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task UntickingClosedEnablesTheTimes()
    {
        var cut = RenderEditor();

        await cut.InvokeAsync(() => cut.Find("tr[data-day=Wednesday] input.closed").Change(false));

        _hours.Single(h => h.Day == DayOfWeek.Wednesday).IsClosed.Should().BeFalse();
        cut.Find("tr[data-day=Wednesday] input.opens").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task ChangingTimesUpdatesTheBoundHours()
    {
        var cut = RenderEditor();

        await cut.InvokeAsync(() => cut.Find("tr[data-day=Monday] input.opens").Change("07:30"));
        await cut.InvokeAsync(() => cut.Find("tr[data-day=Monday] input.closes").Change("15:00"));

        var monday = _hours.Single(h => h.Day == DayOfWeek.Monday);
        monday.Opens.Should().Be(new TimeOnly(7, 30));
        monday.Closes.Should().Be(new TimeOnly(15, 0));
    }

    [Fact]
    public async Task TimeWithSecondsFromTheBrowserIsAccepted()
    {
        var cut = RenderEditor();

        await cut.InvokeAsync(() => cut.Find("tr[data-day=Monday] input.opens").Change("06:45:00"));

        _hours.Single(h => h.Day == DayOfWeek.Monday).Opens.Should().Be(new TimeOnly(6, 45));
        cut.Find("tr[data-day=Monday] input.opens").GetAttribute("value").Should().Be("06:45");
    }

    [Fact]
    public async Task ClearingATimeLeavesItEmpty()
    {
        var cut = RenderEditor();

        await cut.InvokeAsync(() => cut.Find("tr[data-day=Monday] input.closes").Change(string.Empty));

        _hours.Single(h => h.Day == DayOfWeek.Monday).Closes.Should().BeNull();
    }

    private IRenderedComponent<OpeningHoursEditor> RenderEditor() =>
        Render<OpeningHoursEditor>(p => p.Add(c => c.Hours, _hours));
}
