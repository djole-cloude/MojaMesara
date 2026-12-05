using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Account;

/// <summary>Sign-in credentials. The validation messages are what the sign-in form shows (Serbian, Latin script).</summary>
public sealed class LoginRequest
{
    [Required(ErrorMessage = "Email je obavezan.")]
    [EmailAddress(ErrorMessage = "Unesite ispravnu email adresu.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; } = string.Empty;
}
