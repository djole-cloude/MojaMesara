namespace MojaMesara.Contracts.Account;

/// <summary>Who is signed in. Anonymous callers get <see cref="IsAuthenticated"/> false and no other data.</summary>
public sealed record CurrentUserDto(bool IsAuthenticated, Guid? UserId, string? Email, IReadOnlyList<string> Roles)
{
    public static CurrentUserDto Anonymous { get; } = new(false, null, null, []);
}
