using Microsoft.AspNetCore.Components;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.UI.Authentication;
using Refit;

namespace MojaMesara.UI.Features.Account.Components;

public partial class LoginDisplay
{
    private bool _isBusy;
    private string? _error;

    [Inject] private IAccountApiClient AccountApi { get; set; } = null!;
    [Inject] private ApiAuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private static string Initial(string? name) => string.IsNullOrWhiteSpace(name) ? "?" : name[..1];

    private async Task LogoutAsync()
    {
        _isBusy = true;
        _error = null;
        try
        {
            await AccountApi.LogoutAsync();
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
