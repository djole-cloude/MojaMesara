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
    private bool _passwordShown;
    private string? _error;

    [Inject] private IAccountApiClient AccountApi { get; set; } = null!;
    [Inject] private ApiAuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    /// <summary>Links such as "Otvori svoju mesaru" preselect the role; anything unknown is ignored.</summary>
    [SupplyParameterFromQuery(Name = "role")] private string? PreselectedRole { get; set; }

    private string PasswordInputType => _passwordShown ? "text" : "password";

    private string PasswordShownState => _passwordShown ? "true" : "false";

    private string PasswordToggleLabel => _passwordShown ? "Sakrij" : "Prikaži";

    protected override void OnInitialized()
    {
        if (PreselectedRole is not null && AuthRoles.SelfService.Contains(PreselectedRole, StringComparer.Ordinal))
        {
            _request.Role = PreselectedRole;
        }

        _editContext = new EditContext(_request);
    }

    private void TogglePassword() => _passwordShown = !_passwordShown;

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
