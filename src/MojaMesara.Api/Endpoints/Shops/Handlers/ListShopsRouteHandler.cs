using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Api.Endpoints.Shops.Handlers;

internal static class ListShopsRouteHandler
{
    [ProducesResponseType<PagedResult<ShopSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Lists shops by name, one page at a time, optionally only those in one city.")]
    internal static async Task<IResult> HandleAsync(
        IQueryDispatcher dispatcher,
        string? city = null,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(new ListShopsQuery(city, page, pageSize), cancellationToken);
        return result.ToHttpResult();
    }
}
