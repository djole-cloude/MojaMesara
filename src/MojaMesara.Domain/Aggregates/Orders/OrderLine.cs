using MojaMesara.Domain.Aggregates.Products;

namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>
/// One product on an order. Name, unit and unit price are copied from the product when the order is placed and
/// never read from the live product again. Child of <see cref="Order"/>; created only through the root.
/// </summary>
public sealed class OrderLine
{
    /// <summary>Upper bound for a line quantity in any unit; the order total cap keeps money inside its column.</summary>
    public const decimal MaxQuantity = 100m;

    private OrderLine()
    {
    }

    private OrderLine(int lineNumber, ProductId productId, string productName, ProductUnit unit, decimal unitPrice, decimal quantity)
    {
        LineNumber = lineNumber;
        ProductId = productId;
        ProductName = productName;
        Unit = unit;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = TotalOf(unitPrice, quantity);
    }

    /// <summary>1-based position on the order, in the order the customer listed the products.</summary>
    public int LineNumber { get; private set; }

    /// <summary>The product ordered. Kept as a plain value: the product may later change or be deleted.</summary>
    public ProductId ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public ProductUnit Unit { get; private set; }

    /// <summary>Price in RSD per <see cref="Unit"/> at the time of ordering.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Kilograms in 0.1 steps, or a whole number of pieces or 100 g portions.</summary>
    public decimal Quantity { get; private set; }

    /// <summary><see cref="UnitPrice"/> × <see cref="Quantity"/>, rounded half away from zero to two decimals.</summary>
    public decimal LineTotal { get; private set; }

    /// <summary>
    /// Unit price × quantity in RSD. Only a kilogram quantity with a decimal (0.1 steps) can give a third
    /// decimal; that product is rounded half away from zero to whole para. Whole quantities need no rounding.
    /// </summary>
    public static decimal TotalOf(decimal unitPrice, decimal quantity) =>
        decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Whether <paramref name="quantity"/> is allowed for <paramref name="unit"/>: kilograms from 0.1 in 0.1
    /// steps, pieces and 100 g portions as whole numbers from 1; never more than <see cref="MaxQuantity"/>.
    /// </summary>
    public static bool IsValidQuantity(ProductUnit unit, decimal quantity)
    {
        if (quantity <= 0m || quantity > MaxQuantity)
        {
            return false;
        }

        var decimals = unit == ProductUnit.Kilogram ? 1 : 0;
        return decimal.Round(quantity, decimals) == quantity;
    }

    internal static OrderLine Create(int lineNumber, ProductId productId, string? productName, ProductUnit unit, decimal unitPrice, decimal quantity)
    {
        if (productId.Value == Guid.Empty)
        {
            throw new ArgumentException("Stavka porudžbine mora imati proizvod.");
        }

        var name = productName?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > Product.NameMaxLength)
        {
            throw new ArgumentException("Stavka porudžbine mora imati naziv proizvoda.");
        }

        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentException($"Jedinica {(int)unit} nije poznata.");
        }

        if (unitPrice <= 0m || unitPrice > Product.MaxPrice || decimal.Round(unitPrice, 2) != unitPrice)
        {
            throw new ArgumentException($"Cena proizvoda „{name}“ nije ispravna.");
        }

        if (!IsValidQuantity(unit, quantity))
        {
            throw new ArgumentException(unit == ProductUnit.Kilogram
                ? $"Količina za „{name}“ mora biti od 0,1 do {MaxQuantity:0} kg, u koracima od 0,1 kg."
                : $"Količina za „{name}“ mora biti ceo broj od 1 do {MaxQuantity:0}.");
        }

        return new OrderLine(lineNumber, productId, name, unit, unitPrice, quantity);
    }
}
