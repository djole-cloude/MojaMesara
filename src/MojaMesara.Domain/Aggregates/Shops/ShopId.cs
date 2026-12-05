namespace MojaMesara.Domain.Aggregates.Shops;

/// <summary>Typed identifier of a <see cref="Shop"/>. Contracts carry the plain <see cref="Guid"/>.</summary>
public readonly record struct ShopId(Guid Value)
{
    public static implicit operator ShopId(Guid value) => new(value);

    /// <summary>A new time-ordered id; <paramref name="now"/> is the business now, so tests stay deterministic.</summary>
    public static ShopId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static ShopId FromGuid(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
