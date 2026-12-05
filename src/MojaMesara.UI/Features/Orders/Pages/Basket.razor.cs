using Microsoft.AspNetCore.Components;

namespace MojaMesara.UI.Features.Orders.Pages;

/// <summary>The customer's baskets, one per shop, each continuing to that shop's checkout.</summary>
public partial class Basket : IDisposable
{
    [Inject] private BasketState BasketState { get; set; } = null!;

    public void Dispose()
    {
        BasketState.Changed -= OnBasketChanged;
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized() => BasketState.Changed += OnBasketChanged;

    private void OnBasketChanged() => InvokeAsync(StateHasChanged);
}
