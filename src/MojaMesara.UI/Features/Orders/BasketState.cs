using Microsoft.AspNetCore.Components.Authorization;
using MojaMesara.Contracts.Products;

namespace MojaMesara.UI.Features.Orders;

/// <summary>
/// The customer's basket, one per shop, kept in the browser for this session only (a scoped service, never
/// static fields). A basket becomes one order with its shop. Prices here are what the shop page showed and serve
/// only as an estimate: the server reads names and prices again when the order is placed. The basket empties
/// when the signed-in user changes, so nobody inherits someone else's basket on a shared device.
/// </summary>
public sealed class BasketState : IDisposable
{
    private readonly List<ShopBasket> _baskets = [];
    private readonly AuthenticationStateProvider _authentication;

    public BasketState(AuthenticationStateProvider authentication)
    {
        _authentication = authentication;
        _authentication.AuthenticationStateChanged += ClearOnUserChange;
    }

    /// <summary>Raised after any change, so the header badge and open pages can re-render.</summary>
    public event Action? Changed;

    /// <summary>Baskets with at least one line, in the order they were started.</summary>
    public IReadOnlyList<ShopBasket> Baskets => _baskets;

    /// <summary>Number of lines (different products) across every shop; the header badge shows it.</summary>
    public int LineCount => _baskets.Sum(b => b.Lines.Count);

    public ShopBasket? For(Guid shopId) => _baskets.Find(b => b.ShopId == shopId);

    /// <summary>The quantity of <paramref name="productId"/> in its shop's basket, or null.</summary>
    public decimal? QuantityOf(Guid shopId, Guid productId) =>
        For(shopId)?.Lines.FirstOrDefault(l => l.ProductId == productId)?.Quantity;

    /// <summary>Puts <paramref name="quantity"/> of the product in its shop's basket, replacing an earlier quantity.</summary>
    public void Put(ProductDto product, string shopName, decimal quantity)
    {
        ArgumentNullException.ThrowIfNull(product);

        var basket = For(product.ShopId);
        if (basket is null)
        {
            basket = new ShopBasket(product.ShopId, shopName);
            _baskets.Add(basket);
        }

        var line = basket.Lines.Find(l => l.ProductId == product.ProductId);
        if (line is null)
        {
            basket.Lines.Add(new BasketLine(product.ProductId, product.Name, product.Unit, product.Price, quantity));
        }
        else
        {
            line.Quantity = quantity;
        }

        Changed?.Invoke();
    }

    public void SetQuantity(Guid shopId, Guid productId, decimal quantity)
    {
        var line = For(shopId)?.Lines.Find(l => l.ProductId == productId);
        if (line is null)
        {
            return;
        }

        line.Quantity = quantity;
        Changed?.Invoke();
    }

    public void Remove(Guid shopId, Guid productId)
    {
        var basket = For(shopId);
        if (basket is null || basket.Lines.RemoveAll(l => l.ProductId == productId) == 0)
        {
            return;
        }

        if (basket.Lines.Count == 0)
        {
            _baskets.Remove(basket);
        }

        Changed?.Invoke();
    }

    /// <summary>Empties one shop's basket, for example after its order was placed.</summary>
    public void Clear(Guid shopId)
    {
        if (_baskets.RemoveAll(b => b.ShopId == shopId) > 0)
        {
            Changed?.Invoke();
        }
    }

    public void Dispose() => _authentication.AuthenticationStateChanged -= ClearOnUserChange;

    private void ClearOnUserChange(Task<AuthenticationState> state)
    {
        if (_baskets.Count == 0)
        {
            return;
        }

        _baskets.Clear();
        Changed?.Invoke();
    }
}

/// <summary>One shop's basket: becomes one order with that shop.</summary>
public sealed class ShopBasket(Guid shopId, string shopName)
{
    public Guid ShopId { get; } = shopId;

    public string ShopName { get; } = shopName;

    public List<BasketLine> Lines { get; } = [];

    /// <summary>Estimated total from the prices the shop page showed; the order's total comes from the server.</summary>
    public decimal EstimatedTotal => Lines.Sum(l => l.EstimatedTotal);
}

/// <summary>A product and quantity in a basket.</summary>
public sealed class BasketLine(Guid productId, string name, ProductUnit unit, decimal unitPrice, decimal quantity)
{
    public Guid ProductId { get; } = productId;

    public string Name { get; } = name;

    public ProductUnit Unit { get; } = unit;

    public decimal UnitPrice { get; } = unitPrice;

    public decimal Quantity { get; set; } = quantity;

    /// <summary>The same rounding the server applies to a line (half away from zero, two decimals).</summary>
    public decimal EstimatedTotal => decimal.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero);
}
