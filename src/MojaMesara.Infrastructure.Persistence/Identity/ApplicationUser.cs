using Microsoft.AspNetCore.Identity;

namespace MojaMesara.Infrastructure.Persistence.Identity;

/// <summary>An account. Domain data refers to it only by its id, never by this type.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
}
