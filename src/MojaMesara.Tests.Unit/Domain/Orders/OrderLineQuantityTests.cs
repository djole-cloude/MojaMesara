using System.Globalization;
using AwesomeAssertions;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Tests.Unit.Orders;

namespace MojaMesara.Tests.Unit.Domain.Orders;

[Trait("Category", "Unit")]
public sealed class OrderLineQuantityTests
{
    [Theory]
    [InlineData(ProductUnit.Kilogram, "0.1", true)]
    [InlineData(ProductUnit.Kilogram, "0.5", true)]
    [InlineData(ProductUnit.Kilogram, "2.30", true)]
    [InlineData(ProductUnit.Kilogram, "100", true)]
    [InlineData(ProductUnit.Kilogram, "0", false)]
    [InlineData(ProductUnit.Kilogram, "0.05", false)]
    [InlineData(ProductUnit.Kilogram, "1.25", false)]
    [InlineData(ProductUnit.Kilogram, "-0.5", false)]
    [InlineData(ProductUnit.Kilogram, "100.1", false)]
    [InlineData(ProductUnit.Piece, "1", true)]
    [InlineData(ProductUnit.Piece, "12", true)]
    [InlineData(ProductUnit.Piece, "0", false)]
    [InlineData(ProductUnit.Piece, "1.5", false)]
    [InlineData(ProductUnit.Piece, "101", false)]
    [InlineData(ProductUnit.HundredGrams, "3", true)]
    [InlineData(ProductUnit.HundredGrams, "0.1", false)]
    [InlineData(ProductUnit.HundredGrams, "2.5", false)]
    public void QuantityRulesFollowTheUnit(ProductUnit unit, string quantity, bool valid)
    {
        OrderLine.IsValidQuantity(unit, decimal.Parse(quantity, CultureInfo.InvariantCulture)).Should().Be(valid);
    }

    [Fact]
    public void WholeUnitMessageAsksForAWholeNumber()
    {
        var act = () => OrderTestData.NewOrder(lines: [OrderTestData.Draft(unit: ProductUnit.Piece, quantity: 1.5m)]);

        act.Should().Throw<ArgumentException>().WithMessage("*ceo broj*");
    }
}
