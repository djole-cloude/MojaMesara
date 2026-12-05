using System.Net;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Shops;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Shops.Pages;

/// <summary>A shop's public profile.</summary>
public partial class ShopDetails
{
    internal const string NotFoundMessage = "Mesara nije pronađena.";

    private ShopDto? _shop;
    private string? _error;

    [Inject] private IShopsApiClient ShopsApi { get; set; } = null!;

    [Parameter] public Guid ShopId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        _shop = null;
        _error = null;
        try
        {
            _shop = await ShopsApi.GetShopByIdAsync(ShopId);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _error = NotFoundMessage;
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
}
