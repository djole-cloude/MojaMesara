using System.Security.Claims;
using ForEach.Conduit;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Application.Abstractions;

/// <summary>
/// Account work behind the auth transport endpoints: creating users and validating credentials.
/// Issuing and clearing the session cookie stays in the API, which owns the HTTP context.
/// </summary>
public interface IAccountService
{
    /// <summary>Creates a user with one self-service role. Fails with a validation or conflict error.</summary>
    Task<ValueResult<Guid>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the principal to sign in for valid credentials, or an unauthorized error. The error never
    /// says whether the email exists.
    /// </summary>
    Task<ValueResult<ClaimsPrincipal>> ValidateCredentialsAsync(LoginRequest request, string authenticationType, CancellationToken cancellationToken = default);
}
