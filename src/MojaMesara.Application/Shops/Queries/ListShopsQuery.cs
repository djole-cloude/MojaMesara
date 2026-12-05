using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Queries;

/// <summary>Public, paged shop list sorted by name, optionally only the shops in one city (case-insensitive).</summary>
public sealed record ListShopsQuery(string? City, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IQuery<PagedResult<ShopSummaryDto>>;

internal sealed class ListShopsQueryHandler(IReadOnlyRepository<Shop> shopRepository)
    : IQueryHandler<ListShopsQuery, PagedResult<ShopSummaryDto>>
{
    public async ValueTask<ValueResult<PagedResult<ShopSummaryDto>>> Handle(
        ListShopsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return ValueResult<PagedResult<ShopSummaryDto>>.Failure(Error.Validation("Page must be 1 or greater."));
        }

        if (query.PageSize is < 1 or > PageRequest.MaxPageSize)
        {
            return ValueResult<PagedResult<ShopSummaryDto>>.Failure(
                Error.Validation($"Page size must be between 1 and {PageRequest.MaxPageSize}."));
        }

        var city = string.IsNullOrWhiteSpace(query.City) ? null : Address.NormalizeCity(query.City);

        var page = await shopRepository.GetPagedArrayAsync(
            ShopMapper.ToSummaryProjection,
            new PageRequest(query.Page, query.PageSize),
            city is null ? null : shop => shop.NormalizedCity == city,
            shops => shops.OrderBy(shop => shop.Name).ThenBy(shop => shop.Id),
            cancellationToken).ConfigureAwait(false);

        return ValueResult<PagedResult<ShopSummaryDto>>.Success(page);
    }
}
