using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.UI.Features.Orders.Components;

/// <summary>
/// An order as both the customer and the shop see it: shop, status, pickup in Belgrade time, lines with the
/// prices copied at order time, total and note. Actions come in as child content.
/// </summary>
public partial class OrderSummary
{
    [Parameter]
    [EditorRequired]
    public OrderDto Order { get; set; } = new();

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
