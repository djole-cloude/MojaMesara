using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Domain.Common;

namespace MojaMesara.Domain.Aggregates.Products;

/// <summary>
/// A product a butcher shop offers. Belongs to exactly one shop (<see cref="ShopId"/>), set once at creation;
/// only that shop's owner may change it (invariant owner-only-writes). Prices are Serbian dinars with at most
/// two decimals and are never rounded silently. Instants are UTC (invariant business-time).
/// </summary>
public sealed class Product : AggregateRoot<ProductId>
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    /// <summary>Upper bound for a price in RSD; keeps every valid price well inside the numeric(10,2) column.</summary>
    public const decimal MaxPrice = 1_000_000m;

    private Product()
    {
    }

    /// <summary>The shop that offers the product. Set once at creation, from the owner's own shop only.</summary>
    public ShopId ShopId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ProductCategory Category { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Price in RSD per <see cref="Unit"/>: greater than zero, at most two decimals.</summary>
    public decimal Price { get; private set; }

    public ProductUnit Unit { get; private set; }

    /// <summary>Whether the shop has the product right now; an unavailable product stays listed.</summary>
    public bool IsAvailable { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public static Product Create(
        ShopId shopId,
        string? name,
        ProductCategory category,
        string? description,
        decimal price,
        ProductUnit unit,
        bool isAvailable,
        DateTimeOffset now)
    {
        if (shopId.Value == Guid.Empty)
        {
            throw new ArgumentException("A product needs a shop.", nameof(shopId));
        }

        EnsureUtc(now);

        var product = new Product
        {
            Id = ProductId.New(now),
            ShopId = shopId,
            CreatedAt = now,
        };
        product.ChangeDetails(name, category, description, price, unit, isAvailable, now);
        return product;
    }

    /// <summary>Replaces every editable detail. Every part is validated before anything changes.</summary>
    public void ChangeDetails(
        string? name,
        ProductCategory category,
        string? description,
        decimal price,
        ProductUnit unit,
        bool isAvailable,
        DateTimeOffset now)
    {
        EnsureUtc(now);

        var validName = Optional(name, "Name", NameMaxLength) ?? throw new ArgumentException("Name is required.");
        var validDescription = Optional(description, "Description", DescriptionMaxLength);
        var validPrice = ValidPrice(price);
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentException($"Category {(int)category} is not known.");
        }

        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentException($"Unit {(int)unit} is not known.");
        }

        Name = validName;
        Category = category;
        Description = validDescription;
        Price = validPrice;
        Unit = unit;
        IsAvailable = isAvailable;
        ChangedAt = now;
    }

    /// <summary>Marks the product as in stock or out of stock. Setting the current state again changes nothing.</summary>
    public void SetAvailability(bool isAvailable, DateTimeOffset now)
    {
        EnsureUtc(now);

        if (IsAvailable == isAvailable)
        {
            return;
        }

        IsAvailable = isAvailable;
        ChangedAt = now;
    }

    /// <summary>
    /// The price as stored: greater than zero, at most <see cref="MaxPrice"/>, and no value beyond two decimals.
    /// Trailing zeros are fine (1.290 is 1.29); 1.295 is rejected rather than rounded.
    /// </summary>
    private static decimal ValidPrice(decimal price)
    {
        if (price <= 0m)
        {
            throw new ArgumentException("Price must be greater than zero.");
        }

        if (price > MaxPrice)
        {
            throw new ArgumentException($"Price must be at most {MaxPrice} RSD.");
        }

        var cents = decimal.Round(price, 2);
        if (cents != price)
        {
            throw new ArgumentException("Price can have at most two decimals.");
        }

        return cents;
    }

    private static void EnsureUtc(DateTimeOffset now)
    {
        if (now.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Instants are stored in UTC (invariant business-time).", nameof(now));
        }
    }

    private static string? Optional(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} must be at most {maxLength} characters.");
        }

        return trimmed;
    }
}
