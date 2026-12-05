using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Account;

/// <summary>
/// Self-service registration of a shop owner or a customer. The validation messages are what the
/// registration form shows (Serbian, Latin script).
/// </summary>
public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Email je obavezan.")]
    [EmailAddress(ErrorMessage = "Unesite ispravnu email adresu.")]
    [MaxLength(256, ErrorMessage = "Email može imati najviše 256 znakova.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    [MinLength(8, ErrorMessage = "Lozinka mora imati najmanje 8 znakova.")]
    [MaxLength(128, ErrorMessage = "Lozinka može imati najviše 128 znakova.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>One of <see cref="AuthRoles.SelfService"/>.</summary>
    [Required(ErrorMessage = "Izaberite vrstu naloga.")]
    public string Role { get; set; } = AuthRoles.Customer;
}
