using System.Security.Claims;
using ForEach.Conduit;
using Microsoft.AspNetCore.Identity;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Infrastructure.Persistence.Identity;

internal sealed class AccountService(
    UserManager<ApplicationUser> userManager,
    IUserClaimsPrincipalFactory<ApplicationUser> principalFactory) : IAccountService
{
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<ValueResult<Guid>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!AuthRoles.SelfService.Contains(request.Role, StringComparer.Ordinal))
        {
            return ValueResult<Guid>.Failure(Error.Validation($"Role must be one of: {string.Join(", ", AuthRoles.SelfService)}."));
        }

        if (await userManager.FindByEmailAsync(request.Email).ConfigureAwait(false) is not null)
        {
            return ValueResult<Guid>.Failure(Error.Conflict("An account with this email already exists."));
        }

        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var created = await userManager.CreateAsync(user, request.Password).ConfigureAwait(false);
        if (!created.Succeeded)
        {
            return ValueResult<Guid>.Failure(Error.Aggregate(created.Errors.Select(e => e.Description)));
        }

        var roleAdded = await userManager.AddToRoleAsync(user, request.Role).ConfigureAwait(false);
        if (!roleAdded.Succeeded)
        {
            // A missing seeded role is a deployment error, not a user error.
            throw new InvalidOperationException($"Could not assign role '{request.Role}': {string.Join("; ", roleAdded.Errors.Select(e => e.Description))}");
        }

        return ValueResult<Guid>.Success(user.Id);
    }

    public async Task<ValueResult<ClaimsPrincipal>> ValidateCredentialsAsync(LoginRequest request, string authenticationType, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await userManager.FindByEmailAsync(request.Email).ConfigureAwait(false);
        if (user is null)
        {
            return ValueResult<ClaimsPrincipal>.Failure(Error.Unauthorized(InvalidCredentials));
        }

        if (await userManager.IsLockedOutAsync(user).ConfigureAwait(false))
        {
            return ValueResult<ClaimsPrincipal>.Failure(Error.Unauthorized(InvalidCredentials));
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password).ConfigureAwait(false))
        {
            await userManager.AccessFailedAsync(user).ConfigureAwait(false);
            return ValueResult<ClaimsPrincipal>.Failure(Error.Unauthorized(InvalidCredentials));
        }

        await userManager.ResetAccessFailedCountAsync(user).ConfigureAwait(false);

        var principal = await principalFactory.CreateAsync(user).ConfigureAwait(false);
        var identity = new ClaimsIdentity(principal.Claims, authenticationType);
        return ValueResult<ClaimsPrincipal>.Success(new ClaimsPrincipal(identity));
    }
}
