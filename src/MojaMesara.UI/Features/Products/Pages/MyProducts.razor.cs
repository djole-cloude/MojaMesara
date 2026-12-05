using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MojaMesara.Contracts.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Products;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Products.Pages;

/// <summary>
/// The shop owner's own products: list with an availability switch, an inline add and edit form, and a delete
/// that asks for confirmation inside the row. The form edits a copy of the product's <c>Details</c>, so
/// cancelling leaves the list untouched; the server validates and owns every rule.
/// </summary>
public partial class MyProducts
{
    internal const string Created = "Proizvod je dodat. Kupci ga već vide.";
    internal const string Saved = "Izmene su sačuvane.";
    internal const string Deleted = "Proizvod je obrisan.";

    private List<MyProductDto>? _products;
    private bool _noShop;
    private string? _loadError;
    private string? _status;
    private string? _rowError;

    private SaveProductRequest? _form;
    private EditContext? _editContext;
    private Guid? _editingId;
    private string _priceText = string.Empty;
    private string? _priceError;
    private string? _formError;
    private bool _isSaving;

    private Guid? _busyId;
    private Guid? _confirmDeleteId;

    [Inject] private IProductsApiClient ProductsApi { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _products = [.. await ProductsApi.ListMyProductsAsync()];
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // The only 404 of this route: the owner has no shop yet.
            _noShop = true;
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

    private static string RowClass(MyProductDto item) =>
        item.Details.IsAvailable ? "my-product" : "my-product product-unavailable";

    private bool IsBusy(MyProductDto item) => _busyId == item.ProductId;

    /// <summary>
    /// The switch is a button, not a checkbox: a checkbox flips itself in the browser, and after a failed call
    /// Blazor would see no change to render and leave it showing the wrong state.
    /// </summary>
    private static string AriaChecked(MyProductDto item) => item.Details.IsAvailable ? "true" : "false";

    private void StartNew() => OpenForm(new SaveProductRequest(), editingId: null, priceText: string.Empty);

    private void StartEdit(MyProductDto item) =>
        OpenForm(item.Details with { }, item.ProductId, ProductText.PriceForInput(item.Details.Price));

    private void CancelForm()
    {
        _form = null;
        _editContext = null;
        _editingId = null;
    }

    private void OpenForm(SaveProductRequest form, Guid? editingId, string priceText)
    {
        _form = form;
        _editContext = new EditContext(form);
        _editingId = editingId;
        _priceText = priceText;
        _priceError = null;
        _formError = null;
        _status = null;
        _confirmDeleteId = null;
    }

    private void OnPriceChanged(ChangeEventArgs e)
    {
        _priceText = e.Value as string ?? string.Empty;
        ApplyPrice();
    }

    /// <summary>Parses the typed price into the form; keeps the message when it does not parse.</summary>
    private bool ApplyPrice()
    {
        if (PriceInput.TryParse(_priceText, out var price, out var error))
        {
            _form!.Price = price;
            _priceError = null;
            return true;
        }

        _priceError = error;
        return false;
    }

    private async Task SaveAsync()
    {
        if (_form is null || _editContext is null)
        {
            return;
        }

        var priceOk = ApplyPrice();
        var valid = _editContext.Validate();
        if (!priceOk || !valid)
        {
            return;
        }

        _isSaving = true;
        _formError = null;
        try
        {
            if (_editingId is { } productId)
            {
                Replace(await ProductsApi.UpdateMyProductAsync(productId, _form));
                _status = Saved;
            }
            else
            {
                _products!.Add(await ProductsApi.CreateMyProductAsync(_form));
                SortByName();
                _status = Created;
            }

            CancelForm();
        }
        catch (ApiException ex)
        {
            _formError = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _formError = ApiErrorMessage.Unreachable;
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task ToggleAsync(MyProductDto item)
    {
        _busyId = item.ProductId;
        _rowError = null;
        _status = null;
        try
        {
            var request = new SetProductAvailabilityRequest { IsAvailable = !item.Details.IsAvailable };
            Replace(await ProductsApi.SetMyProductAvailabilityAsync(item.ProductId, request));
        }
        catch (ApiException ex)
        {
            _rowError = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _rowError = ApiErrorMessage.Unreachable;
        }
        finally
        {
            _busyId = null;
        }
    }

    private void AskDelete(MyProductDto item)
    {
        _confirmDeleteId = item.ProductId;
        _rowError = null;
        _status = null;
    }

    private void CancelDelete() => _confirmDeleteId = null;

    private async Task DeleteAsync(MyProductDto item)
    {
        _busyId = item.ProductId;
        _rowError = null;
        try
        {
            await ProductsApi.DeleteMyProductAsync(item.ProductId);
            _products!.RemoveAll(p => p.ProductId == item.ProductId);
            _confirmDeleteId = null;
            if (_editingId == item.ProductId)
            {
                CancelForm();
            }

            _status = Deleted;
        }
        catch (ApiException ex)
        {
            _rowError = ApiErrorMessage.From(ex);
        }
        catch (HttpRequestException)
        {
            _rowError = ApiErrorMessage.Unreachable;
        }
        finally
        {
            _busyId = null;
        }
    }

    private void Replace(MyProductDto saved)
    {
        var index = _products!.FindIndex(p => p.ProductId == saved.ProductId);
        if (index >= 0)
        {
            _products[index] = saved;
        }
        else
        {
            _products.Add(saved);
        }

        SortByName();
    }

    private void SortByName() =>
        _products!.Sort((a, b) => string.Compare(a.Details.Name, b.Details.Name, StringComparison.OrdinalIgnoreCase));
}
