using MojaMesara.Contracts.Shops;

namespace MojaMesara.UI.Features.Shops;

/// <summary>Serbian (Latin) display text and presentation helpers shared by the shop pages.</summary>
internal static class ShopText
{
    internal const string Unreachable = "Server nije dostupan. Proverite vezu i pokušajte ponovo.";
    internal const string Fallback = "Došlo je do greške. Pokušajte ponovo.";
    internal const string Closed = "Zatvoreno";

    private static readonly DayOfWeek[] WeekFromMonday =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    internal static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Ponedeljak",
        DayOfWeek.Tuesday => "Utorak",
        DayOfWeek.Wednesday => "Sreda",
        DayOfWeek.Thursday => "Četvrtak",
        DayOfWeek.Friday => "Petak",
        DayOfWeek.Saturday => "Subota",
        _ => "Nedelja",
    };

    /// <summary>Opening hours in display order, Monday first.</summary>
    internal static IEnumerable<OpeningHoursDto> MondayFirst(IEnumerable<OpeningHoursDto> hours) =>
        hours.OrderBy(h => Array.IndexOf(WeekFromMonday, h.Day));

    /// <summary>"08:00–16:00", or <see cref="Closed"/>.</summary>
    internal static string Hours(OpeningHoursDto hours) =>
        hours.IsClosed || hours.Opens is null || hours.Closes is null
            ? Closed
            : $"{hours.Opens:HH\\:mm}–{hours.Closes:HH\\:mm}";

    /// <summary>The form's starting state for a new shop: every weekday, closed.</summary>
    internal static List<OpeningHoursDto> ClosedWeek() =>
        [.. WeekFromMonday.Select(day => new OpeningHoursDto { Day = day, IsClosed = true })];
}
