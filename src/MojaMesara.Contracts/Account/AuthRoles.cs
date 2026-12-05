namespace MojaMesara.Contracts.Account;

/// <summary>Role names shared by the API and the UI. A user holds exactly one of the self-service roles.</summary>
public static class AuthRoles
{
    public const string ShopOwner = "ShopOwner";
    public const string Customer = "Customer";

    /// <summary>Roles a user may choose at registration. Any other role is assigned only by an administrator.</summary>
    public static IReadOnlyList<string> SelfService { get; } = [ShopOwner, Customer];
}
