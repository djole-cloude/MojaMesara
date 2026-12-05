using MojaMesara.Contracts.Products;
using Refit;

namespace MojaMesara.Infrastructure.HttpClients.ApiClients.Products;

/// <summary>Mirror of the API's product routes (public reads and the owner's /v1/shops/mine/products).</summary>
public interface IProductsApiClient
{
    /// <summary>Lists a shop's products, available first and then by name, optionally only one category.</summary>
    [Get("/v1/shops/{shopId}/products")]
    Task<IReadOnlyList<ProductDto>> ListShopProductsAsync(
        Guid shopId,
        ProductCategory? category = null,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a product by its identifier.</summary>
    [Get("/v1/products/{productId}")]
    Task<ProductDto> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>The signed-in owner's products; a 404 <see cref="ApiException"/> until the shop exists.</summary>
    [Get("/v1/shops/mine/products")]
    Task<IReadOnlyList<MyProductDto>> ListMyProductsAsync(CancellationToken cancellationToken = default);

    [Post("/v1/shops/mine/products")]
    Task<MyProductDto> CreateMyProductAsync([Body] SaveProductRequest request, CancellationToken cancellationToken = default);

    [Put("/v1/shops/mine/products/{productId}")]
    Task<MyProductDto> UpdateMyProductAsync(Guid productId, [Body] SaveProductRequest request, CancellationToken cancellationToken = default);

    [Delete("/v1/shops/mine/products/{productId}")]
    Task DeleteMyProductAsync(Guid productId, CancellationToken cancellationToken = default);

    [Put("/v1/shops/mine/products/{productId}/availability")]
    Task<MyProductDto> SetMyProductAvailabilityAsync(
        Guid productId,
        [Body] SetProductAvailabilityRequest request,
        CancellationToken cancellationToken = default);
}
