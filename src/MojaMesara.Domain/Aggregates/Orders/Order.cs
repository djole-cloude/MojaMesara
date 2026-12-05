using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Domain.Common;

namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>
/// A customer's order with one shop, picked up in the shop. Visible only to that customer and that shop
/// (invariant owner-only-writes). Lines copy name, unit and price at order time. Instants, including the pickup
/// slot, are UTC (invariant business-time). The status changes only through <see cref="CancelByCustomer"/> and
/// <see cref="ChangeStatusByShop"/>, which enforce the flow.
/// </summary>
public sealed class Order : AggregateRoot<OrderId>
{
    public const int NoteMaxLength = 500;
    public const int MaxLines = 50;

    /// <summary>Upper bound for an order total in RSD; keeps every total and line total inside numeric(10,2).</summary>
    public const decimal MaxTotal = 10_000_000m;

    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    /// <summary>The Identity user id of the customer. Set once, from the current user only.</summary>
    public Guid CustomerUserId { get; private set; }

    public ShopId ShopId { get; private set; }

    /// <summary>The shop's name when the order was placed, so the customer's list needs no other table.</summary>
    public string ShopName { get; private set; } = string.Empty;

    public IReadOnlyCollection<OrderLine> Lines => _lines;

    /// <summary>UTC instant the customer comes to the shop.</summary>
    public DateTimeOffset PickupAt { get; private set; }

    /// <summary>Optional note for the butcher.</summary>
    public string? Note { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>Sum of the line totals in RSD.</summary>
    public decimal Total { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    /// <summary>
    /// Places an order. Every rule is checked before the order exists; a broken rule throws
    /// <see cref="ArgumentException"/> with a message for the customer (Serbian).
    /// </summary>
    public static Order Place(
        Guid customerUserId,
        ShopId shopId,
        string? shopName,
        IEnumerable<OrderLineDraft> lines,
        IEnumerable<DailyOpeningHours> shopOpeningHours,
        DateTimeOffset pickupAt,
        string? note,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(shopOpeningHours);
        EnsureUtc(now);

        if (customerUserId == Guid.Empty)
        {
            throw new ArgumentException("An order needs a customer.", nameof(customerUserId));
        }

        if (shopId.Value == Guid.Empty)
        {
            throw new ArgumentException("An order needs a shop.", nameof(shopId));
        }

        var validShopName = shopName?.Trim();
        if (string.IsNullOrEmpty(validShopName) || validShopName.Length > Shop.NameMaxLength)
        {
            throw new ArgumentException("An order needs the shop's name.", nameof(shopName));
        }

        var drafts = lines.ToList();
        if (drafts.Count == 0)
        {
            throw new ArgumentException("Porudžbina mora imati bar jedan proizvod.");
        }

        if (drafts.Count > MaxLines)
        {
            throw new ArgumentException($"Porudžbina može imati najviše {MaxLines} proizvoda.");
        }

        if (drafts.Select(d => d.ProductId).Distinct().Count() != drafts.Count)
        {
            throw new ArgumentException("Svaki proizvod može biti samo jednom u porudžbini.");
        }

        var validLines = drafts
            .Select((d, index) => OrderLine.Create(index + 1, d.ProductId, d.ProductName, d.Unit, d.UnitPrice, d.Quantity))
            .ToList();
        var total = validLines.Sum(line => line.LineTotal);
        if (total > MaxTotal)
        {
            throw new ArgumentException($"Porudžbina može iznositi najviše {MaxTotal:0} RSD.");
        }

        var utcPickup = pickupAt.ToUniversalTime();
        if (PickupSlotRule.Check(utcPickup, now, shopOpeningHours) is { } slotError)
        {
            throw new ArgumentException(slotError);
        }

        var validNote = note?.Trim();
        if (string.IsNullOrEmpty(validNote))
        {
            validNote = null;
        }
        else if (validNote.Length > NoteMaxLength)
        {
            throw new ArgumentException($"Napomena može imati najviše {NoteMaxLength} znakova.");
        }

        var order = new Order
        {
            Id = OrderId.New(now),
            CustomerUserId = customerUserId,
            ShopId = shopId,
            ShopName = validShopName,
            PickupAt = utcPickup,
            Note = validNote,
            Status = OrderStatus.Placed,
            Total = total,
            CreatedAt = now,
            ChangedAt = now,
        };
        order._lines.AddRange(validLines);
        return order;
    }

    /// <summary>Whether the customer may still cancel an order in <paramref name="status"/>: only while Placed.</summary>
    public static bool CustomerMayCancel(OrderStatus status) => status == OrderStatus.Placed;

    /// <summary>The statuses a shop may move an order in <paramref name="status"/> to, in the order buttons show them.</summary>
    public static IReadOnlyList<OrderStatus> NextStatusesForShop(OrderStatus status) => status switch
    {
        OrderStatus.Placed => [OrderStatus.Ready, OrderStatus.Cancelled],
        OrderStatus.Ready => [OrderStatus.PickedUp, OrderStatus.Cancelled],
        _ => [],
    };

    /// <summary>Whether the shop may move this order to <paramref name="target"/> now.</summary>
    public bool ShopMayChangeTo(OrderStatus target) => NextStatusesForShop(Status).Contains(target);

    /// <summary>The customer cancels. Allowed only while Placed; check <see cref="CustomerMayCancel"/> first.</summary>
    public void CancelByCustomer(DateTimeOffset now)
    {
        EnsureUtc(now);
        if (!CustomerMayCancel(Status))
        {
            throw new InvalidOperationException($"An order in status {Status} cannot be cancelled by the customer.");
        }

        Status = OrderStatus.Cancelled;
        ChangedAt = now;
    }

    /// <summary>The shop moves the order on. Allowed only along the flow; check <see cref="ShopMayChangeTo"/> first.</summary>
    public void ChangeStatusByShop(OrderStatus target, DateTimeOffset now)
    {
        EnsureUtc(now);
        if (!ShopMayChangeTo(target))
        {
            throw new InvalidOperationException($"A shop cannot move an order from {Status} to {target}.");
        }

        Status = target;
        ChangedAt = now;
    }

    private static void EnsureUtc(DateTimeOffset now)
    {
        if (now.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Instants are stored in UTC (invariant business-time).", nameof(now));
        }
    }
}
