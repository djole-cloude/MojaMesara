using MojaMesara.Contracts.Account;
using Refit;

namespace MojaMesara.Infrastructure.HttpClients.ApiClients.Account;

/// <summary>Mirror of the API's /v1/account routes.</summary>
public interface IAccountApiClient
{
    [Post("/v1/account/register")]
    Task<Guid> RegisterAsync([Body] RegisterRequest request, CancellationToken cancellationToken = default);

    [Post("/v1/account/login")]
    Task LoginAsync([Body] LoginRequest request, CancellationToken cancellationToken = default);

    [Post("/v1/account/logout")]
    Task LogoutAsync(CancellationToken cancellationToken = default);

    [Get("/v1/account/me")]
    Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}
