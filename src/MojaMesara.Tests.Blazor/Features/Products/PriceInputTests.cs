using System.Globalization;
using AwesomeAssertions;
using MojaMesara.UI.Features.Products;

namespace MojaMesara.Tests.Blazor.Features.Products;

[Trait("Category", "Blazor")]
public sealed class PriceInputTests
{
    [Theory]
    [InlineData("1290", "1290")]
    [InlineData("1290,5", "1290.5")]
    [InlineData("1290,50", "1290.50")]
    [InlineData("12.50", "12.50")]
    [InlineData("1.290,00", "1290.00")]
    [InlineData("1,290.00", "1290.00")]
    [InlineData("1.000.000,00", "1000000.00")]
    [InlineData(" 1 290,00 ", "1290.00")]
    [InlineData("0,01", "0.01")]
    [InlineData("007", "7")]
    public void AcceptedInputsParseToTheExpectedPrice(string text, string expected)
    {
        PriceInput.TryParse(text, out var price, out var error).Should().BeTrue();

        price.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
        error.Should().BeNull();
    }

    [Theory]
    [InlineData("", PriceInput.Required)]
    [InlineData("   ", PriceInput.Required)]
    [InlineData(null, PriceInput.Required)]
    [InlineData("abc", PriceInput.NotANumber)]
    [InlineData("-1", PriceInput.NotANumber)]
    [InlineData("12,", PriceInput.NotANumber)]
    [InlineData(",50", PriceInput.NotANumber)]
    [InlineData("1,2,3", PriceInput.NotANumber)]
    [InlineData("1.29.0,00", PriceInput.NotANumber)]
    [InlineData("12 RSD", PriceInput.NotANumber)]
    [InlineData("1.290", PriceInput.TooManyDecimals)]
    [InlineData("12,345", PriceInput.TooManyDecimals)]
    [InlineData("0", PriceInput.NotPositive)]
    [InlineData("0,00", PriceInput.NotPositive)]
    [InlineData("1000000,01", PriceInput.TooHigh)]
    [InlineData("99999999999999999999999999999999", PriceInput.TooHigh)]
    public void RejectedInputsExplainWhy(string? text, string expected)
    {
        PriceInput.TryParse(text, out var price, out var error).Should().BeFalse();

        error.Should().Be(expected);
        price.Should().Be(0m);
    }

    [Fact]
    public void TheLargestPriceIsAccepted()
    {
        PriceInput.TryParse("1.000.000", out _, out var error).Should().BeFalse("a lone separator kind repeated is not a decimal number");
        PriceInput.TryParse("1000000", out var price, out error).Should().BeTrue();

        price.Should().Be(1_000_000m);
        error.Should().BeNull();
    }
}
