using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MojaMesara.Contracts.Shops;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Shops.Pages;

/// <summary>
/// The shop owner's own shop: a create form until the shop exists, an edit form afterwards. The form binds
/// to the profile the API returns and sends it back as is; the server validates and owns the rules.
/// </summary>
public partial class MyShop
{
    private SaveShopRequest _request = new();
    private EditContext? _editContext;
    private bool _isNew;
    private bool _isSaving;
    private bool _saved;
    private string? _loadError;
    private string? _error;

    [Inject] private IShopsApiClient ShopsApi { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var shop = await ShopsApi.GetMyShopAsync();
            Edit(shop.Profile, isNew: false);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            Edit(new SaveShopRequest { OpeningHours = ShopText.ClosedWeek() }, isNew: true);
        }
        catch (ApiException ex)
        {
            _loadError = ApiErrorMessage.From(ex, ShopText.Fallback);
        }
        catch (HttpRequestException)
        {
            _loadError = ShopText.Unreachable;
        }
    }

    private async Task SaveAsync()
    {
        _isSaving = true;
        _saved = false;
        _error = null;
        try
        {
            var shop = _isNew
                ? await ShopsApi.CreateMyShopAsync(_request)
                : await ShopsApi.UpdateMyShopAsync(_request);
            Edit(shop.Profile, isNew: false);
            _saved = true;
        }
        catch (ApiException ex)
        {
            _error = ApiErrorMessage.From(ex, ShopText.Fallback);
        }
        catch (HttpRequestException)
        {
            _error = ShopText.Unreachable;
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void Edit(SaveShopRequest profile, bool isNew)
    {
        _request = profile;
        _editContext = new EditContext(_request);
        _isNew = isNew;
    }
}
