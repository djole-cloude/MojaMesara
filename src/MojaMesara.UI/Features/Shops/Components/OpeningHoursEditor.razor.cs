using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.UI.Features.Shops.Components;

/// <summary>
/// Edits a shop's weekly opening hours in place: one row per weekday, Monday first. The server validates
/// the times (open before close, both times on an open day).
/// </summary>
public partial class OpeningHoursEditor
{
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<OpeningHoursDto> Hours { get; set; } = [];
}
