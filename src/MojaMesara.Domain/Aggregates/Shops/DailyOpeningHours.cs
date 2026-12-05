namespace MojaMesara.Domain.Aggregates.Shops;

/// <summary>
/// Opening hours of a shop on one weekday, as Belgrade wall-clock times (invariant business-time). A closed
/// day has neither an opening nor a closing time. Child of <see cref="Shop"/>; changed only through the root.
/// </summary>
public sealed class DailyOpeningHours
{
    private DailyOpeningHours()
    {
    }

    private DailyOpeningHours(DayOfWeek day, TimeOnly? opens, TimeOnly? closes)
    {
        Day = day;
        Opens = opens;
        Closes = closes;
    }

    public DayOfWeek Day { get; private set; }

    public TimeOnly? Opens { get; private set; }

    public TimeOnly? Closes { get; private set; }

    public bool IsClosed => Opens is null;

    /// <summary>An open day. Overnight hours are not supported: the shop must open before it closes.</summary>
    public static DailyOpeningHours Open(DayOfWeek day, TimeOnly opens, TimeOnly closes)
    {
        EnsureDefined(day);
        if (closes <= opens)
        {
            throw new ArgumentException($"On {day} the shop must open before it closes.");
        }

        return new DailyOpeningHours(day, opens, closes);
    }

    public static DailyOpeningHours Closed(DayOfWeek day)
    {
        EnsureDefined(day);
        return new DailyOpeningHours(day, null, null);
    }

    internal void CopyTimesFrom(DailyOpeningHours other)
    {
        Opens = other.Opens;
        Closes = other.Closes;
    }

    private static void EnsureDefined(DayOfWeek day)
    {
        if (!Enum.IsDefined(day))
        {
            throw new ArgumentException($"'{(int)day}' is not a weekday.");
        }
    }
}
