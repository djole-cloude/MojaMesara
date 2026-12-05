namespace MojaMesara.Application.Abstractions;

/// <summary>
/// The caller of the current request. Handlers read the owner of new data and check ownership through
/// this port, never from the request body (invariant owner-only-writes).
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The signed-in user's id, or <c>null</c> for an anonymous caller.</summary>
    Guid? UserId { get; }

    bool IsInRole(string role);
}
