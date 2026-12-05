using System.ComponentModel.DataAnnotations;

namespace MojaMesara.Contracts.Products;

/// <summary>
/// Body for creating or changing one of the caller's own products. It carries no shop: the shop is always the
/// signed-in owner's own (invariant owner-only-writes). The limits mirror the Product aggregate, which has the
/// final say; the messages are what the product form shows (Serbian, Latin script). A record with setters, so
/// the form binds to it and edits a copy made with <c>with { }</c>.
/// </summary>
public sealed record SaveProductRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(200, ErrorMessage = "Naziv može imati najviše 200 znakova.")]
    public string Name { get; set; } = string.Empty;

    public ProductCategory Category { get; set; } = ProductCategory.Beef;

    [MaxLength(2000, ErrorMessage = "Opis može imati najviše 2000 znakova.")]
    public string? Description { get; set; }

    /// <summary>Price in RSD per <see cref="Unit"/>: greater than zero, at most 1,000,000 and two decimals.</summary>
    [Range(
        typeof(decimal),
        "0.01",
        "1000000",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Cena mora biti veća od nule i najviše 1.000.000 RSD.")]
    public decimal Price { get; set; }

    public ProductUnit Unit { get; set; } = ProductUnit.Kilogram;

    public bool IsAvailable { get; set; } = true;
}
