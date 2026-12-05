using System.Net;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>
/// One of the customer's orders; also the success page after checkout (<c>?placed=true</c>). Cancelling is
/// offered while the server says <see cref="OrderDto.CanCancel"/> and is confirmed inside the page.
/// </summary>
public partial class MyOrderDetail
{
    internal const string NotFoundMessage = "Porudžbina nije pronađena.";

    private OrderDto? _order;
    private string? _error;
    private string? _actionError;
    private bool _confirmCancel;
    private bool _isBusy;

    [Inject] private IOrdersApiClient OrdersApi { get; set; } = null!;

    [Parameter] public Guid OrderId { get; set; }

    [SupplyParameterFromQuery(Name = "placed")] private bool Placed { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        _order = null;
        _error = null;
        try
        {
            _order = await OrdersApi.GetMyOrderAsync(OrderId);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _error = NotFoundMessage;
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

    private async Task CancelAsync()
    {
        _isBusy = true;
        _actionError = null;
        try
        {
            _order = await OrdersApi.CancelMyOrderAsync(OrderId);
            _confirmCancel = false;
        }
        catch (ApiException ex)
        {
            _actionError = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _actionError = ApiErrorMessage.Unreachable;
        }
        finally
        {
            _isBusy = false;
        }
    }
}
