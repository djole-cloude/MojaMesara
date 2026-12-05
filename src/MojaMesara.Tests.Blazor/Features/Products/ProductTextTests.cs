using AwesomeAssertions;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Products;

namespace MojaMesara.Tests.Blazor.Features.Products;

[Trait("Category", "Blazor")]
public sealed class ProductTextTests
{
    [Theory]
    [InlineData("1290", ProductUnit.Kilogram, "1.290,00 RSD / kg")]
    [InlineData("89.9", ProductUnit.HundredGrams, "89,90 RSD / 100 g")]
    [InlineData("450", ProductUnit.Piece, "450,00 RSD / komad")]
    [InlineData("1000000", ProductUnit.Kilogram, "1.000.000,00 RSD / kg")]
    [InlineData("0.5", ProductUnit.Kilogram, "0,50 RSD / kg")]
    public void PricePerUnitIsFormattedTheSerbianWay(string price, ProductUnit unit, string expected)
    {
        ProductText.PricePerUnit(decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), unit).Should().Be(expected);
    }

    [Fact]
    public void PriceForInputHasNoGroupingAndParsesBack()
    {
        var text = ProductText.PriceForInput(1290.5m);

        text.Should().Be("1290,50");
        PriceInput.TryParse(text, out var price, out _).Should().BeTrue();
        price.Should().Be(1290.5m);
    }

    [Fact]
    public void EveryCategoryHasASerbianNameAndItsOwnImage()
    {
        ProductText.Categories.Select(ProductText.CategoryName)
            .Should().Equal("Junetina", "Svinjetina", "Piletina", "Jagnjetina", "Suhomesnato", "Ostalo");
        ProductText.Categories.Select(ProductText.ImageFor).Should().OnlyHaveUniqueItems()
            .And.AllSatisfy(src => src.Should().StartWith("_content/MojaMesara.UI/images/cat-"));
    }

    [Fact]
    public void EveryCategoryImageExists()
    {
        var images = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "MojaMesara.UI", "wwwroot", "images");

        foreach (var src in ProductText.Categories.Select(ProductText.ImageFor))
        {
            File.Exists(Path.Combine(images, Path.GetFileName(src))).Should().BeTrue(src);
        }
    }
}
