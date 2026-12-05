using System.Globalization;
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

    /// <summary>A time input's value is always "HH:mm" (or "HH:mm:ss"), never culture-formatted.</summary>
    internal static string? FormatTime(TimeOnly? time) => time?.ToString("HH:mm", CultureInfo.InvariantCulture);

    internal static TimeOnly? ParseTime(object? value) =>
        TimeOnly.TryParse(value as string, CultureInfo.InvariantCulture, out var time) ? time : null;
}
