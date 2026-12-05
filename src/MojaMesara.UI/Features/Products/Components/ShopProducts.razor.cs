using System.Net;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Products;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Orders;
using MojaMesara.UI.Features.Orders.Components;
using Refit;

namespace MojaMesara.UI.Features.Products.Components;

/// <summary>
/// A shop's products on its public page: category filters, one card per product, unavailable products dimmed
/// with a "Trenutno nema" badge. The list is loaded once in the server's order (available first, then by name)
/// and the filters only narrow what is shown, so a filter never costs a request and only categories the shop
/// actually offers get one. A customer puts available products in this shop's basket (<see cref="BasketState"/>)
/// with a quantity stepper; an anonymous visitor is sent to sign in; a shop owner sees no basket controls.
/// </summary>
public partial class ShopProducts
{
    internal const string ShopNotFoundMessage = "Ponuda ove mesare nije pronađena.";

    private IReadOnlyList<ProductDto>? _products;
    private ProductCategory? _selected;
    private string? _error;
    private readonly Dictionary<Guid, decimal> _chosen = [];
    private Guid _loadedShopId;

    [Inject] private IProductsApiClient ProductsApi { get; set; } = null!;
    [Inject] private BasketState BasketState { get; set; } = null!;

    [Parameter]
    [EditorRequired]
    public Guid ShopId { get; set; }

    /// <summary>The shop's name, kept with its basket so the basket page can show it.</summary>
    [Parameter]
    public string ShopName { get; set; } = string.Empty;

    private ShopBasket? Basket => BasketState.For(ShopId);

    private string CheckoutHref => $"checkout/{ShopId}";

    private string SignInHref => $"account/login?returnUrl={Uri.EscapeDataString($"shops/{ShopId}")}";

    private IEnumerable<ProductCategory> PresentCategories =>
        ProductText.Categories.Where(category => _products!.Any(product => product.Category == category));

    private IEnumerable<ProductDto> Visible =>
        _selected is { } category ? _products!.Where(product => product.Category == category) : _products!;

    protected override async Task OnParametersSetAsync()
    {
        if (ShopId == _loadedShopId && (_products is not null || _error is not null))
        {
            return;
        }

        _loadedShopId = ShopId;
        _products = null;
        _selected = null;
        _error = null;
        try
        {
            _products = await ProductsApi.ListShopProductsAsync(ShopId);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _error = ShopNotFoundMessage;
        }
        catch (ApiException ex)
        {
            _error = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _error = ApiErrorMessage.Unreachable;
        }
    }

    private static string CardClass(ProductDto product) =>
        product.IsAvailable ? "product-card" : "product-card product-unavailable";

    private string Pressed(ProductCategory? category) => _selected == category ? "true" : "false";

    private void Select(ProductCategory? category) => _selected = category;

    private decimal Chosen(ProductDto product) =>
        _chosen.TryGetValue(product.ProductId, out var quantity)
            ? quantity
            : BasketState.QuantityOf(ShopId, product.ProductId) ?? QuantityStepper.DefaultFor(product.Unit);

    private void Choose(ProductDto product, decimal quantity) => _chosen[product.ProductId] = quantity;

    private string AddLabel(ProductDto product) =>
        BasketState.QuantityOf(ShopId, product.ProductId) is null ? "Dodaj u korpu" : "Izmeni količinu";

    private void AddToBasket(ProductDto product) => BasketState.Put(product, ShopName, Chosen(product));
}
