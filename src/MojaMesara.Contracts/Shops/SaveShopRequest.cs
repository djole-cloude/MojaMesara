using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Shops;

/// <summary>
/// Body for creating or updating the caller's own shop. It carries no owner and no id: the owner is always
/// the signed-in user (invariant owner-only-writes). The limits mirror the Shop aggregate, which has the
/// final say.
/// </summary>
public sealed class SaveShopRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Street { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>Up to one entry per weekday; a missing day is closed.</summary>
    public List<OpeningHoursDto> OpeningHours { get; set; } = [];
}
