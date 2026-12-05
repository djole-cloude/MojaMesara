using AwesomeAssertions;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Products;

namespace MojaMesara.Tests.Unit.Domain.Products;

[Trait("Category", "Unit")]
public sealed class ProductTests
{
    private static readonly ShopId Shop = ShopId.FromGuid(new Guid("55555555-5555-5555-5555-555555555555"));
    private static readonly DateTimeOffset Now = ProductTestData.Now;

    [Fact]
    public void CreateSetsEveryDetailAndBothInstants()
    {
        var product = Product.Create(Shop, "  Svinjski vrat ", ProductCategory.Pork, " Za roštilj ", 890.5m, ProductUnit.Kilogram, true, Now);

        product.ShopId.Should().Be(Shop);
        product.Name.Should().Be("Svinjski vrat");
        product.Description.Should().Be("Za roštilj");
        product.Category.Should().Be(ProductCategory.Pork);
        product.Price.Should().Be(890.50m);
        product.Unit.Should().Be(ProductUnit.Kilogram);
        product.IsAvailable.Should().BeTrue();
        product.CreatedAt.Should().Be(Now);
        product.ChangedAt.Should().Be(Now);
        product.Id.Value.Version.Should().Be(7);
    }

    [Fact]
    public void CreateWithoutShopThrows()
    {
        var act = () => Product.Create(default, "Vrat", ProductCategory.Pork, null, 890m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("A product needs a shop.*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateWithoutNameThrows(string? name)
    {
        var act = () => Product.Create(Shop, name, ProductCategory.Pork, null, 890m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Name is required.");
    }

    [Fact]
    public void CreateWithTooLongNameThrows()
    {
        var act = () => Product.Create(Shop, new string('a', Product.NameMaxLength + 1), ProductCategory.Pork, null, 890m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Name must be at most 200 characters.");
    }

    [Fact]
    public void CreateWithTooLongDescriptionThrows()
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, new string('a', Product.DescriptionMaxLength + 1), 890m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Description must be at most 2000 characters.");
    }

    [Fact]
    public void BlankDescriptionIsStoredAsNull()
    {
        var product = Product.Create(Shop, "Vrat", ProductCategory.Pork, "  ", 890m, ProductUnit.Kilogram, true, Now);

        product.Description.Should().BeNull();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-0.01")]
    public void PriceOfZeroOrLessIsRejected(string price)
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, null, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Price must be greater than zero.");
    }

    [Fact]
    public void PriceAboveTheMaximumIsRejected()
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, null, Product.MaxPrice + 0.01m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Price must be at most*");
    }

    [Fact]
    public void PriceWithAThirdDecimalIsRejectedNotRounded()
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, null, 12.345m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Price can have at most two decimals.");
    }

    [Fact]
    public void TrailingZerosBeyondTwoDecimalsAreAccepted()
    {
        var product = Product.Create(Shop, "Vrat", ProductCategory.Pork, null, 1.290m, ProductUnit.Kilogram, true, Now);

        product.Price.Should().Be(1.29m);
    }

    [Fact]
    public void SmallestAndLargestPricesAreAccepted()
    {
        Product.Create(Shop, "A", ProductCategory.Pork, null, 0.01m, ProductUnit.Piece, true, Now).Price.Should().Be(0.01m);
        Product.Create(Shop, "B", ProductCategory.Pork, null, Product.MaxPrice, ProductUnit.Piece, true, Now).Price.Should().Be(Product.MaxPrice);
    }

    [Fact]
    public void UnknownCategoryIsRejected()
    {
        var act = () => Product.Create(Shop, "Vrat", (ProductCategory)99, null, 890m, ProductUnit.Kilogram, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Category 99 is not known.");
    }

    [Fact]
    public void UnknownUnitIsRejected()
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, null, 890m, 0, true, Now);

        act.Should().Throw<ArgumentException>().WithMessage("Unit 0 is not known.");
    }

    [Fact]
    public void NonUtcInstantIsRejected()
    {
        var act = () => Product.Create(Shop, "Vrat", ProductCategory.Pork, null, 890m, ProductUnit.Kilogram, true, new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.FromHours(1)));

        act.Should().Throw<ArgumentException>().WithMessage("Instants are stored in UTC*");
    }

    [Fact]
    public void ChangeDetailsReplacesEverythingAndKeepsCreatedAt()
    {
        var product = ProductTestData.NewProduct(Shop);
        var later = Now.AddHours(3);

        product.ChangeDetails("Pileći file", ProductCategory.Chicken, "Sveže", 650m, ProductUnit.HundredGrams, false, later);

        product.Name.Should().Be("Pileći file");
        product.Category.Should().Be(ProductCategory.Chicken);
        product.Unit.Should().Be(ProductUnit.HundredGrams);
        product.Price.Should().Be(650m);
        product.IsAvailable.Should().BeFalse();
        product.CreatedAt.Should().Be(Now);
        product.ChangedAt.Should().Be(later);
    }

    [Fact]
    public void InvalidChangeLeavesTheProductUnchanged()
    {
        var product = ProductTestData.NewProduct(Shop, name: "Biftek");

        var act = () => product.ChangeDetails("Novo ime", ProductCategory.Beef, null, 0m, ProductUnit.Kilogram, true, Now.AddHours(1));

        act.Should().Throw<ArgumentException>();
        product.Name.Should().Be("Biftek");
        product.ChangedAt.Should().Be(Now);
    }

    [Fact]
    public void SetAvailabilityChangesTheFlagAndStampsChangedAt()
    {
        var product = ProductTestData.NewProduct(Shop);

        product.SetAvailability(false, Now.AddMinutes(5));

        product.IsAvailable.Should().BeFalse();
        product.ChangedAt.Should().Be(Now.AddMinutes(5));
    }

    [Fact]
    public void SettingTheSameAvailabilityChangesNothing()
    {
        var product = ProductTestData.NewProduct(Shop);

        product.SetAvailability(true, Now.AddMinutes(5));

        product.ChangedAt.Should().Be(Now);
    }
}
