using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Shops.Pages;

/// <summary>Public shop list. The city filter and the page live in the query string, so a list can be linked.</summary>
public partial class ShopList
{
    private PagedResult<ShopSummaryDto>? _page;
    private string? _cityInput;
    private string? _error;

    [Inject] private IShopsApiClient ShopsApi { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "city")]
    private string? City { get; set; }

    [SupplyParameterFromQuery(Name = "page")]
    private int? Page { get; set; }

    private bool HasPrevious => _page is { Page: > 1 };

    private bool HasNext => _page is not null && _page.Page * _page.PageSize < _page.TotalCount;

    protected override async Task OnParametersSetAsync()
    {
        _cityInput = City;
        _error = null;
        _page = null;
        try
        {
            _page = await ShopsApi.ListShopsAsync(string.IsNullOrWhiteSpace(City) ? null : City, Math.Max(Page ?? 1, 1));
        }
        catch (ApiException ex)
        {
            _error = ApiErrorMessage.From(ex, ShopText.Fallback);
        }
        catch (HttpRequestException)
        {
            _error = ShopText.Unreachable;
        }
    }

    private void Search() => NavigateTo(_cityInput, 1);

    private void PreviousPage() => NavigateTo(City, (_page?.Page ?? 2) - 1);

    private void NextPage() => NavigateTo(City, (_page?.Page ?? 0) + 1);

    private void NavigateTo(string? city, int page)
    {
        var query = string.IsNullOrWhiteSpace(city) ? $"?page={page}" : $"?city={Uri.EscapeDataString(city.Trim())}&page={page}";
        Navigation.NavigateTo("shops" + query);
    }
}
