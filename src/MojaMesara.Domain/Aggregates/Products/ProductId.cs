namespace MojaMesara.Domain.Aggregates.Products;

/// <summary>Typed identifier of a <see cref="Product"/>. Contracts carry the plain <see cref="Guid"/>.</summary>
public readonly record struct ProductId(Guid Value)
{
    public static implicit operator ProductId(Guid value) => new(value);

    /// <summary>A new time-ordered id; <paramref name="now"/> is the business now, so tests stay deterministic.</summary>
    public static ProductId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static ProductId FromGuid(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
