using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Shops;

/// <summary>
/// Body for creating or updating the caller's own shop. It carries no owner and no id: the owner is always
/// the signed-in user (invariant owner-only-writes). The limits mirror the Shop aggregate, which has the
/// final say; the messages are what the shop form shows (Serbian, Latin script).
/// </summary>
public sealed class SaveShopRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(200, ErrorMessage = "Naziv može imati najviše 200 znakova.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ulica je obavezna.")]
    [MaxLength(200, ErrorMessage = "Ulica može imati najviše 200 znakova.")]
    public string Street { get; set; } = string.Empty;

    [Required(ErrorMessage = "Grad je obavezan.")]
    [MaxLength(100, ErrorMessage = "Grad može imati najviše 100 znakova.")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Poštanski broj je obavezan.")]
    [MaxLength(20, ErrorMessage = "Poštanski broj može imati najviše 20 znakova.")]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(50, ErrorMessage = "Telefon može imati najviše 50 znakova.")]
    public string? Phone { get; set; }

    [MaxLength(2000, ErrorMessage = "Opis može imati najviše 2000 znakova.")]
    public string? Description { get; set; }

    /// <summary>Up to one entry per weekday; a missing day is closed.</summary>
    public List<OpeningHoursDto> OpeningHours { get; set; } = [];
}
