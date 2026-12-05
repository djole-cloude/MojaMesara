using System.Net;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>
/// One order of the owner's shop with its lines, the customer's email and note, and one button per status the
/// server allows next (<see cref="ShopOrderDto.NextStatuses"/>); cancelling is confirmed inside the page.
/// </summary>
public partial class ShopOrderDetail
{
    internal const string NotFoundMessage = "Porudžbina nije pronađena.";

    private ShopOrderDto? _order;
    private string? _error;
    private string? _actionError;
    private string? _status;
    private bool _confirmCancel;
    private bool _isBusy;
    private OrderStatus? _busyStatus;

    [Inject] private IOrdersApiClient OrdersApi { get; set; } = null!;

    [Parameter] public Guid OrderId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        _order = null;
        _error = null;
        try
        {
            _order = await OrdersApi.GetShopOrderAsync(OrderId);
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

    private static string ActionClass(OrderStatus next) =>
        next == OrderStatus.Cancelled ? "btn btn-ghost status-action" : "btn btn-primary status-action";

    private Task ActAsync(OrderStatus next)
    {
        if (next == OrderStatus.Cancelled)
        {
            _confirmCancel = true;
            _status = null;
            return Task.CompletedTask;
        }

        return ChangeAsync(next);
    }

    private async Task ChangeAsync(OrderStatus next)
    {
        _isBusy = true;
        _busyStatus = next;
        _actionError = null;
        _status = null;
        try
        {
            _order = await OrdersApi.ChangeShopOrderStatusAsync(OrderId, new ChangeOrderStatusRequest { Status = next });
            _status = $"Status je sada „{OrderText.StatusName(_order.Order.Status)}“.";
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
            _busyStatus = null;
        }
    }
}
