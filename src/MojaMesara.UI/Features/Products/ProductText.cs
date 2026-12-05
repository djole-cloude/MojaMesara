using System.Globalization;
using MojaMesara.Contracts.Products;

namespace MojaMesara.UI.Features.Products;

/// <summary>Serbian (Latin) display text and presentation helpers shared by the product views.</summary>
internal static class ProductText
{
    internal const string Unavailable = "Trenutno nema";

    private const string Images = "_content/MojaMesara.UI/images/";

    /// <summary>
    /// Serbian number format built by hand: WebAssembly may not ship the sr-Latn culture data, and the output
    /// must not depend on the browser's locale.
    /// </summary>
    private static readonly NumberFormatInfo SerbianNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = [3],
    };

    /// <summary>Every category, in the order the filters and the form list them.</summary>
    internal static IReadOnlyList<ProductCategory> Categories { get; } =
    [
        ProductCategory.Beef, ProductCategory.Pork, ProductCategory.Chicken,
        ProductCategory.Lamb, ProductCategory.CuredMeat, ProductCategory.Other,
    ];

    /// <summary>Every unit, in the order the form lists them.</summary>
    internal static IReadOnlyList<ProductUnit> Units { get; } = [ProductUnit.Kilogram, ProductUnit.Piece, ProductUnit.HundredGrams];

    internal static string CategoryName(ProductCategory category) => category switch
    {
        ProductCategory.Beef => "Junetina",
        ProductCategory.Pork => "Svinjetina",
        ProductCategory.Chicken => "Piletina",
        ProductCategory.Lamb => "Jagnjetina",
        ProductCategory.CuredMeat => "Suhomesnato",
        _ => "Ostalo",
    };

    internal static string UnitName(ProductUnit unit) => unit switch
    {
        ProductUnit.Kilogram => "kg",
        ProductUnit.Piece => "komad",
        _ => "100 g",
    };

    /// <summary>The category illustration; decorative, the category name is always shown next to it.</summary>
    internal static string ImageFor(ProductCategory category) => Images + category switch
    {
        ProductCategory.Beef => "cat-beef.svg",
        ProductCategory.Pork => "cat-pork.svg",
        ProductCategory.Chicken => "cat-chicken.svg",
        ProductCategory.Lamb => "cat-lamb.svg",
        ProductCategory.CuredMeat => "cat-cured.svg",
        _ => "cat-other.svg",
    };

    /// <summary>"1.290,00 RSD".</summary>
    internal static string Price(decimal price) =>
        price.ToString("#,##0.00", SerbianNumbers) + " RSD";

    /// <summary>"1.290,00 RSD / kg".</summary>
    internal static string PricePerUnit(decimal price, ProductUnit unit) => $"{Price(price)} / {UnitName(unit)}";

    /// <summary>The price as the edit field shows it: "1290,00", no grouping, so it parses back unchanged.</summary>
    internal static string PriceForInput(decimal price) => price.ToString("0.00", SerbianNumbers);
}
