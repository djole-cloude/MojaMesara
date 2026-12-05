namespace MojaMesara.Contracts.Shops;

/// <summary>
/// Opening hours on one weekday as Belgrade wall-clock times. A closed day has <see cref="IsClosed"/> set and
/// no times. Mutable so the shop form can bind to it directly.
/// </summary>
public sealed class OpeningHoursDto
{
    public DayOfWeek Day { get; set; }

    public bool IsClosed { get; set; }

    public TimeOnly? Opens { get; set; }

    public TimeOnly? Closes { get; set; }
}
