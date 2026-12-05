using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Orders.Components;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class QuantityStepperTests : UiTestContext
{
    [Fact]
    public void ShowsTheQuantityWithItsUnit()
    {
        var cut = Stepper(ProductUnit.Kilogram, 1.5m);

        cut.Find(".stepper-value").TextContent.Should().Be("1,5 kg");
    }

    [Fact]
    public async Task KilogramsStepByOneTenth()
    {
        decimal? changed = null;
        var cut = Stepper(ProductUnit.Kilogram, 0.5m, q => changed = q);

        await cut.InvokeAsync(() => cut.Find(".step-up").Click());

        changed.Should().Be(0.6m);
    }

    [Fact]
    public async Task PiecesStepByOne()
    {
        decimal? changed = null;
        var cut = Stepper(ProductUnit.Piece, 3m, q => changed = q);

        await cut.InvokeAsync(() => cut.Find(".step-down").Click());

        changed.Should().Be(2m);
    }

    [Fact]
    public void TheSmallestQuantityCannotGoLower()
    {
        Stepper(ProductUnit.Kilogram, 0.1m).Find(".step-down").HasAttribute("disabled").Should().BeTrue();
        Stepper(ProductUnit.HundredGrams, 1m).Find(".step-down").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void TheMaximumCannotGoHigher()
    {
        var cut = Stepper(ProductUnit.Piece, 100m);

        cut.Find(".step-up").HasAttribute("disabled").Should().BeTrue();
        cut.Find(".step-down").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void ButtonsNameTheProductForScreenReaders()
    {
        var cut = Stepper(ProductUnit.Kilogram, 1m);

        cut.Find(".step-up").GetAttribute("aria-label").Should().Be("Više: Biftek");
        cut.Find(".step-down").GetAttribute("aria-label").Should().Be("Manje: Biftek");
        cut.Find(".stepper").GetAttribute("role").Should().Be("group");
    }

    [Fact]
    public void DisabledStepperDisablesBothButtons()
    {
        var cut = Render<QuantityStepper>(p => p
            .Add(c => c.Unit, ProductUnit.Kilogram)
            .Add(c => c.Value, 1m)
            .Add(c => c.Disabled, true));

        cut.FindAll("button").Should().OnlyContain(b => b.HasAttribute("disabled"));
    }

    private IRenderedComponent<QuantityStepper> Stepper(ProductUnit unit, decimal value, Action<decimal>? changed = null) =>
        Render<QuantityStepper>(p => p
            .Add(c => c.Unit, unit)
            .Add(c => c.Value, value)
            .Add(c => c.Label, "Biftek")
            .Add(c => c.ValueChanged, changed ?? (_ => { })));
}
