using System.Globalization;
using AwesomeAssertions;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Orders;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class OrderTextTests
{
    [Fact]
    public void PickupIsShownInBelgradeTimeAcrossTheDaylightSavingSwitch()
    {
        OrderText.Pickup(new DateTimeOffset(2026, 3, 3, 11, 0, 0, TimeSpan.Zero)).Should().Be("Utorak, 3. mart u 12:00");
        OrderText.Pickup(new DateTimeOffset(2026, 3, 31, 11, 0, 0, TimeSpan.Zero)).Should().Be("Utorak, 31. mart u 13:00");
        OrderText.Pickup(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero)).Should().Be("Petak, 1. januar u 00:30");
    }

    [Theory]
    [InlineData("1.5", ProductUnit.Kilogram, "1,5 kg")]
    [InlineData("0.1", ProductUnit.Kilogram, "0,1 kg")]
    [InlineData("3", ProductUnit.Piece, "3 kom.")]
    [InlineData("2", ProductUnit.HundredGrams, "2 × 100 g")]
    public void QuantityIsCultureFree(string quantity, ProductUnit unit, string expected)
    {
        OrderText.Quantity(decimal.Parse(quantity, CultureInfo.InvariantCulture), unit).Should().Be(expected);
    }

    [Theory]
    [InlineData(1, "1 proizvod")]
    [InlineData(2, "2 proizvoda")]
    [InlineData(5, "5 proizvoda")]
    [InlineData(11, "11 proizvoda")]
    [InlineData(21, "21 proizvod")]
    public void ProductCountUsesTheSerbianForm(int count, string expected)
    {
        OrderText.ProductCount(count).Should().Be(expected);
    }

    [Fact]
    public void EveryStatusHasANameAnIconAndAClass()
    {
        OrderText.Statuses.Select(OrderText.StatusName).Should().Equal("Primljena", "Spremna", "Preuzeta", "Otkazana");
        OrderText.Statuses.Select(OrderText.StatusIcon).Should().OnlyHaveUniqueItems();
        OrderText.StatusClass(OrderStatus.Cancelled).Should().Be("status-badge status-cancelled");
    }
}
