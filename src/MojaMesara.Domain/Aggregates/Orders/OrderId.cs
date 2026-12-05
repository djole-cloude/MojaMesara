namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>Typed identifier of an <see cref="Order"/>. Contracts carry the plain <see cref="Guid"/>.</summary>
public readonly record struct OrderId(Guid Value)
{
    public static implicit operator OrderId(Guid value) => new(value);

    /// <summary>A new time-ordered id; <paramref name="now"/> is the business now, so tests stay deterministic.</summary>
    public static OrderId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static OrderId FromGuid(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
