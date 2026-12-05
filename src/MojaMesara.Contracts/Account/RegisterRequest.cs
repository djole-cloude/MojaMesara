using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Account;

/// <summary>Self-service registration of a shop owner or a customer.</summary>
public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    /// <summary>One of <see cref="AuthRoles.SelfService"/>.</summary>
    [Required]
    public string Role { get; set; } = AuthRoles.Customer;
}
