using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using Refit;

namespace MojaMesara.UI.Authentication;

/// <summary>
/// Asks the API who is signed in. The session itself is the httpOnly cookie, which script never sees;
/// this provider only mirrors it for the UI (AuthorizeView, route guards).
/// </summary>
public sealed class ApiAuthenticationStateProvider(IAccountApiClient accountApi) : AuthenticationStateProvider
{
    internal const string AuthenticationType = "MojaMesara.Cookie";

    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var user = await accountApi.GetCurrentUserAsync();
            return ToState(user);
        }
        catch (ApiException)
        {
            // The API is unreachable or failing: show the anonymous shell instead of crashing the app.
            return Anonymous;
        }
        catch (HttpRequestException)
        {
            return Anonymous;
        }
    }

    /// <summary>Call after sign-in or sign-out so every AuthorizeView re-evaluates.</summary>
    public void NotifyUserChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    internal static AuthenticationState ToState(CurrentUserDto user)
    {
        if (!user.IsAuthenticated || user.UserId is not { } userId)
        {
            return Anonymous;
        }

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, user.Email ?? string.Empty),
        ];
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationType)));
    }
}
