namespace MojaMesara.Domain.Aggregates.Products;

/// <summary>
/// What the price is for. Stored as its number, so the values never change; the contracts enum of the same
/// name carries the same numbers.
/// </summary>
public enum ProductUnit
{
    Kilogram = 1,
    Piece = 2,
    HundredGrams = 3,
}
