using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Account.Pages;

public partial class Login
{
    private readonly LoginRequest _request = new();
    private EditContext _editContext = null!;
    private bool _isBusy;
    private string? _error;

    [Inject] private IAccountApiClient AccountApi { get; set; } = null!;
    [Inject] private ApiAuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "returnUrl")] private string? ReturnUrl { get; set; }

    protected override void OnInitialized() => _editContext = new EditContext(_request);

    private async Task LoginAsync()
    {
        _isBusy = true;
        _error = null;
        try
        {
            await AccountApi.LoginAsync(_request);
            AuthenticationState.NotifyUserChanged();
            Navigation.NavigateTo(LocalUrl.OrHome(ReturnUrl));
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
            _isBusy = false;
        }
    }
}
