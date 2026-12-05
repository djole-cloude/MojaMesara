using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using Refit;

namespace MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;

/// <summary>Mirror of the API's /v1/shops routes.</summary>
public interface IShopsApiClient
{
    /// <summary>Lists shops by name, one page at a time, optionally only those in one city.</summary>
    [Get("/v1/shops")]
    Task<PagedResult<ShopSummaryDto>> ListShopsAsync(
        string? city = null,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a shop's public profile by its identifier.</summary>
    [Get("/v1/shops/{shopId}")]
    Task<ShopDto> GetShopByIdAsync(Guid shopId, CancellationToken cancellationToken = default);

    /// <summary>The signed-in shop owner's shop; a 404 <see cref="ApiException"/> until one is created.</summary>
    [Get("/v1/shops/mine")]
    Task<MyShopDto> GetMyShopAsync(CancellationToken cancellationToken = default);

    [Post("/v1/shops/mine")]
    Task<MyShopDto> CreateMyShopAsync([Body] SaveShopRequest request, CancellationToken cancellationToken = default);

    [Put("/v1/shops/mine")]
    Task<MyShopDto> UpdateMyShopAsync([Body] SaveShopRequest request, CancellationToken cancellationToken = default);
}
