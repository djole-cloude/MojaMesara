using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Domain.Common;

namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>
/// When an order may be picked up. The slot is a UTC instant (invariant business-time); the rule asks which
/// Belgrade day and wall-clock time it is, because opening hours are Belgrade wall-clock values. Converting a
/// UTC instant to Belgrade is never ambiguous, so the daylight-saving switch needs no special case here.
/// </summary>
public static class PickupSlotRule
{
    /// <summary>The shop needs at least this long to prepare an order.</summary>
    public static readonly TimeSpan MinimumLeadTime = TimeSpan.FromHours(2);

    /// <summary>Pickup days offered: the Belgrade today and the following six days.</summary>
    public const int DaysAhead = 7;

    /// <summary>
    /// Null when <paramref name="pickupAt"/> is a valid slot, otherwise the reason (Serbian, shown to the
    /// customer). Valid means: at least <see cref="MinimumLeadTime"/> after <paramref name="now"/>, on one of
    /// the next <see cref="DaysAhead"/> Belgrade days, and from opening time up to (not including) closing time
    /// on that Belgrade day.
    /// </summary>
    public static string? Check(DateTimeOffset pickupAt, DateTimeOffset now, IEnumerable<DailyOpeningHours> openingHours)
    {
        ArgumentNullException.ThrowIfNull(openingHours);

        if (pickupAt < now + MinimumLeadTime)
        {
            return "Vreme preuzimanja mora biti najmanje 2 sata od sada.";
        }

        var localPickup = BusinessTimeZone.ToBelgrade(pickupAt);
        var localToday = DateOnly.FromDateTime(BusinessTimeZone.ToBelgrade(now).DateTime);
        var pickupDay = DateOnly.FromDateTime(localPickup.DateTime);
        if (pickupDay > localToday.AddDays(DaysAhead - 1))
        {
            return $"Preuzimanje možeš zakazati najviše {DaysAhead} dana unapred.";
        }

        var hours = openingHours.FirstOrDefault(day => day.Day == localPickup.DayOfWeek);
        if (hours is not { Opens: { } opens, Closes: { } closes })
        {
            return "Mesara tog dana ne radi.";
        }

        var time = TimeOnly.FromDateTime(localPickup.DateTime);
        if (time < opens || time >= closes)
        {
            return $"Mesara tog dana radi od {opens:HH\\:mm} do {closes:HH\\:mm}.";
        }

        return null;
    }
}
