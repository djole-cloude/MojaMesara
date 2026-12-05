using System.Net;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>
/// The orders of the owner's shop, newest pickup first, filtered by status on the server. A 404 means the owner
/// has no shop yet and shows the way to create it.
/// </summary>
public partial class ShopOrders
{
    private IReadOnlyList<OrderSummaryDto>? _orders;
    private OrderStatus? _status;
    private bool _noShop;
    private bool _isLoading;
    private string? _error;

    [Inject] private IOrdersApiClient OrdersApi { get; set; } = null!;

    protected override Task OnInitializedAsync() => LoadAsync();

    private string Pressed(OrderStatus? status) => _status == status ? "true" : "false";

    private Task FilterAsync(OrderStatus? status)
    {
        _status = status;
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        _orders = null;
        _error = null;
        try
        {
            _orders = await OrdersApi.ListShopOrdersAsync(_status);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // The only 404 of this route: the owner has no shop yet.
            _noShop = true;
        }
        catch (ApiException ex)
        {
            _error = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _error = ApiErrorMessage.Unreachable;
        }
        finally
        {
            _isLoading = false;
        }
    }
}
