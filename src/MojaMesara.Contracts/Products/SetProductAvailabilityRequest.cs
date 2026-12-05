namespace MojaMesara.Contracts.Products;

/// <summary>Body for marking one of the caller's own products as in stock or out of stock.</summary>
public sealed record SetProductAvailabilityRequest
{
    public bool IsAvailable { get; init; }
}
