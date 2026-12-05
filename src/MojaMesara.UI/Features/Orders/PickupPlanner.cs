using MojaMesara.Contracts.Shops;

namespace MojaMesara.UI.Features.Orders;

/// <summary>
/// The pickup choices the checkout offers: the next seven Belgrade days the shop is open, each with slots every
/// 30 minutes from opening time up to (not including) closing time, at least two hours from now. This only
/// narrows what a customer can pick; the server's pickup-slot rule decides, and a slot that expired while the
/// page was open comes back as a readable error. Belgrade wall-clock choices are converted to UTC here, and a
/// local time that does not exist (the spring daylight-saving gap) is never offered.
/// </summary>
internal static class PickupPlanner
{
    internal const int DaysAhead = 7;
    internal static readonly TimeSpan MinimumLeadTime = TimeSpan.FromHours(2);
    internal static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);

    internal static IReadOnlyList<PickupDay> Days(IEnumerable<OpeningHoursDto> openingHours, DateTimeOffset now)
    {
        var hoursByDay = openingHours
            .Where(h => !h.IsClosed && h.Opens is not null && h.Closes is not null)
            .GroupBy(h => h.Day)
            .ToDictionary(g => g.Key, g => g.First());
        var earliest = now + MinimumLeadTime;
        var today = DateOnly.FromDateTime(OrderText.ToBelgrade(now).DateTime);

        var days = new List<PickupDay>();
        for (var offset = 0; offset < DaysAhead; offset++)
        {
            var date = today.AddDays(offset);
            if (!hoursByDay.TryGetValue(date.DayOfWeek, out var hours))
            {
                continue;
            }

            var slots = new List<PickupSlot>();
            // Closing time is at most 23:59 (opening hours never cross midnight), so the loop stays inside the day.
            var closes = hours.Closes!.Value.ToTimeSpan();
            for (var offsetInDay = hours.Opens!.Value.ToTimeSpan(); offsetInDay < closes; offsetInDay += SlotLength)
            {
                var time = TimeOnly.FromTimeSpan(offsetInDay);
                var local = date.ToDateTime(time);
                if (OrderText.Belgrade.IsInvalidTime(local))
                {
                    continue;
                }

                var instant = new DateTimeOffset(local, OrderText.Belgrade.GetUtcOffset(local)).ToUniversalTime();
                if (instant >= earliest)
                {
                    slots.Add(new PickupSlot(time, instant));
                }
            }

            if (slots.Count > 0)
            {
                days.Add(new PickupDay(date, slots));
            }
        }

        return days;
    }
}

/// <summary>A Belgrade calendar day with its pickup slots.</summary>
internal sealed record PickupDay(DateOnly Date, IReadOnlyList<PickupSlot> Slots);

/// <summary>A Belgrade wall-clock time and the UTC instant it is on its day.</summary>
internal sealed record PickupSlot(TimeOnly Time, DateTimeOffset Instant);
