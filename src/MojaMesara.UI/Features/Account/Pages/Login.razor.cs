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
    private bool _passwordShown;
    private string? _error;

    [Inject] private IAccountApiClient AccountApi { get; set; } = null!;
    [Inject] private ApiAuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "returnUrl")] private string? ReturnUrl { get; set; }

    private string PasswordInputType => _passwordShown ? "text" : "password";

    private string PasswordShownState => _passwordShown ? "true" : "false";

    private string PasswordToggleLabel => _passwordShown ? "Sakrij" : "Prikaži";

    protected override void OnInitialized() => _editContext = new EditContext(_request);

    private void TogglePassword() => _passwordShown = !_passwordShown;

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
