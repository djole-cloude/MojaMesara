using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>The customer's orders from every shop, newest pickup first, in the server's order.</summary>
public partial class MyOrders
{
    private IReadOnlyList<OrderSummaryDto>? _orders;
    private string? _error;

    [Inject] private IOrdersApiClient OrdersApi { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _orders = await OrdersApi.ListMyOrdersAsync();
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
}
