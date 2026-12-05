using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Account;

/// <summary>Self-service registration of a shop owner or a customer.</summary>
public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Unesi email adresu.")]
    [EmailAddress(ErrorMessage = "Email adresa nije ispravna.")]
    [MaxLength(256, ErrorMessage = "Email adresa je preduga.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unesi lozinku.")]
    [MinLength(8, ErrorMessage = "Lozinka mora imati najmanje 8 karaktera.")]
    [MaxLength(128, ErrorMessage = "Lozinka je preduga.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>One of <see cref="AuthRoles.SelfService"/>.</summary>
    [Required(ErrorMessage = "Izaberi da li si kupac ili mesar.")]
    public string Role { get; set; } = AuthRoles.Customer;
}
