using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Account.Pages;

public partial class Register
{
    private readonly RegisterRequest _request = new();
    private EditContext _editContext = null!;
    private bool _isBusy;
    private string? _error;

    [Inject] private IAccountApiClient AccountApi { get; set; } = null!;
    [Inject] private ApiAuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    protected override void OnInitialized() => _editContext = new EditContext(_request);

    private async Task RegisterAsync()
    {
        _isBusy = true;
        _error = null;
        try
        {
            await AccountApi.RegisterAsync(_request);

            // Registration does not sign in by itself; sign in with the same credentials right away.
            await AccountApi.LoginAsync(new LoginRequest { Email = _request.Email, Password = _request.Password });
            AuthenticationState.NotifyUserChanged();
            Navigation.NavigateTo("./");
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
