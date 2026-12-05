using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Shops;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>
/// Turns one shop's basket into an order: quantities, pickup day and time from <see cref="PickupPlanner"/>
/// (Belgrade wall clock, sent as UTC), an optional note. Day and time are plain selects bound explicitly with
/// <c>value</c> and <c>@onchange</c> and invariant formats, never <c>@bind</c> on a date or time input (see the
/// time-input gotcha). On success the basket empties and the order's page opens with a confirmation.
/// </summary>
public partial class Checkout : IDisposable
{
    internal const string ShopNotFoundMessage = "Mesara nije pronađena.";
    internal const string ChooseTimeMessage = "Izaberi vreme preuzimanja.";

    private readonly CheckoutForm _form = new();
    private EditContext _editContext = null!;
    private ShopDto? _shop;
    private IReadOnlyList<PickupDay> _days = [];
    private DateOnly? _day;
    private TimeOnly? _time;
    private string? _loadError;
    private string? _slotError;
    private string? _error;
    private bool _isSaving;

    [Inject] private IShopsApiClient ShopsApi { get; set; } = null!;
    [Inject] private IOrdersApiClient OrdersApi { get; set; } = null!;
    [Inject] private BasketState BasketState { get; set; } = null!;
    [Inject] private TimeProvider Time { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [Parameter] public Guid ShopId { get; set; }

    private ShopBasket? Basket => BasketState.For(ShopId);

    private PickupDay? SelectedDay => _days.FirstOrDefault(d => d.Date == _day);

    private string DayValue => _day is { } day ? FormatDay(day) : string.Empty;

    private string TimeValue => _time is { } time ? FormatTime(time) : string.Empty;

    public void Dispose()
    {
        BasketState.Changed -= OnBasketChanged;
        GC.SuppressFinalize(this);
    }

    internal static string FormatDay(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    protected override void OnInitialized()
    {
        _editContext = new EditContext(_form);
        BasketState.Changed += OnBasketChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        _loadError = null;
        try
        {
            _shop = await ShopsApi.GetShopByIdAsync(ShopId);
            _days = PickupPlanner.Days(_shop.OpeningHours, Time.GetUtcNow());
            _day = _days.Count > 0 ? _days[0].Date : null;
            _time = null;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _loadError = ShopNotFoundMessage;
        }
        catch (ApiException ex)
        {
            _loadError = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _loadError = ApiErrorMessage.Unreachable;
        }
    }

    private void OnDayChanged(ChangeEventArgs e)
    {
        _day = DateOnly.TryParseExact(e.Value as string, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
        _time = null;
    }

    private void OnTimeChanged(ChangeEventArgs e)
    {
        _time = TimeOnly.TryParseExact(e.Value as string, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time
            : null;
        if (_time is not null)
        {
            _slotError = null;
        }
    }

    private async Task PlaceAsync()
    {
        if (Basket is not { } basket)
        {
            return;
        }

        var slot = SelectedDay?.Slots.FirstOrDefault(s => s.Time == _time);
        _slotError = slot is null ? ChooseTimeMessage : null;
        var valid = _editContext.Validate();
        if (slot is null || !valid)
        {
            return;
        }

        _isSaving = true;
        _error = null;
        try
        {
            var request = new PlaceOrderRequest
            {
                ShopId = ShopId,
                Lines = [.. basket.Lines.Select(l => new PlaceOrderLineRequest { ProductId = l.ProductId, Quantity = l.Quantity })],
                PickupAt = slot.Instant,
                Note = _form.Note,
            };
            var order = await OrdersApi.PlaceOrderAsync(request);
            BasketState.Clear(ShopId);
            Navigation.NavigateTo($"my-orders/{order.OrderId}?placed=true");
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
            _isSaving = false;
        }
    }

    private void OnBasketChanged() => InvokeAsync(StateHasChanged);
}
