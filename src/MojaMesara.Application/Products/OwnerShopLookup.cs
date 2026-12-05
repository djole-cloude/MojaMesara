using MojaMesara.Application.Abstractions;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products;

/// <summary>
/// Finds the shop of a shop owner. Every owner product use case starts here, so a product is always addressed
/// through the caller's own shop and never through a shop id from the client (invariant owner-only-writes).
/// </summary>
internal static class OwnerShopLookup
{
    /// <summary>
    /// The id of the shop <paramref name="ownerUserId"/> owns, or <c>null</c> without one. The projection is to
    /// <c>ShopId?</c> on purpose: projected to the struct itself, "no match" would come back as an empty id.
    /// </summary>
    internal static Task<ShopId?> FindShopIdOfOwnerAsync(
        this IReadOnlyRepository<Shop> shopRepository,
        Guid ownerUserId,
        CancellationToken cancellationToken) =>
        shopRepository.FirstOrDefaultAsync(shop => shop.OwnerUserId == ownerUserId, shop => (ShopId?)shop.Id, cancellationToken);
}
