namespace MojaMesara.Domain.Common;

/// <summary>
/// The zone in which wall-clock values (opening hours) and "today" are meant: Europe/Belgrade (invariant
/// business-time). Instants stay UTC; this zone is only used to ask which Belgrade day and time an instant is.
/// </summary>
public static class BusinessTimeZone
{
    public const string Id = "Europe/Belgrade";

    public static TimeZoneInfo Belgrade { get; } = TimeZoneInfo.FindSystemTimeZoneById(Id);

    /// <summary>The Belgrade wall-clock date and time of a UTC instant; never ambiguous.</summary>
    public static DateTimeOffset ToBelgrade(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Belgrade);
}
