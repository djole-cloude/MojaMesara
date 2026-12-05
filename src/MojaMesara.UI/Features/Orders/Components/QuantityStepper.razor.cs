using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Products;

namespace MojaMesara.UI.Features.Orders.Components;

/// <summary>
/// Minus and plus buttons around a quantity: 0.1 kg steps from 0.1 kg, whole pieces or 100 g portions from 1,
/// at most 100. Buttons instead of a number field: no culture-dependent parsing, and a phone needs no keyboard.
/// The server checks the same quantity rules when the order is placed.
/// </summary>
public partial class QuantityStepper
{
    internal const decimal Max = 100m;

    [Parameter]
    [EditorRequired]
    public ProductUnit Unit { get; set; }

    [Parameter]
    public decimal Value { get; set; }

    [Parameter]
    public EventCallback<decimal> ValueChanged { get; set; }

    /// <summary>The product name, for the buttons' accessible names.</summary>
    [Parameter]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public bool Disabled { get; set; }

    private decimal Step => StepFor(Unit);

    private bool CanDecrease => Value - Step >= Step;

    private bool CanIncrease => Value + Step <= Max;

    /// <summary>One step for the unit, which is also the smallest quantity.</summary>
    internal static decimal StepFor(ProductUnit unit) => unit == ProductUnit.Kilogram ? 0.1m : 1m;

    /// <summary>The quantity a new basket line starts with: half a kilogram, or one piece or portion.</summary>
    internal static decimal DefaultFor(ProductUnit unit) => unit == ProductUnit.Kilogram ? 0.5m : 1m;

    private Task DecreaseAsync() => CanDecrease ? ValueChanged.InvokeAsync(Value - Step) : Task.CompletedTask;

    private Task IncreaseAsync() => CanIncrease ? ValueChanged.InvokeAsync(Value + Step) : Task.CompletedTask;
}
