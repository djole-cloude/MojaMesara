namespace MojaMesara.Domain.Aggregates.Products;

/// <summary>
/// The kind of meat a product is. Stored as its number, so the values never change; the contracts enum of
/// the same name carries the same numbers.
/// </summary>
public enum ProductCategory
{
    Beef = 1,
    Pork = 2,
    Chicken = 3,
    Lamb = 4,
    CuredMeat = 5,
    Other = 6,
}
