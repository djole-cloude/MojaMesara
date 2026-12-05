using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Account;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Unesi email adresu.")]
    [EmailAddress(ErrorMessage = "Email adresa nije ispravna.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unesi lozinku.")]
    public string Password { get; set; } = string.Empty;
}
