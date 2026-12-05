using AwesomeAssertions;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Tests.Unit.Domain.Shops;

[Trait("Category", "Unit")]
public sealed class AddressAndOpeningHoursTests
{
    [Fact]
    public void AddressCreateTrimsEveryPart()
    {
        var address = Address.Create(" Zmaj Jovina 12 ", " Novi Sad ", " 21000 ");

        address.Street.Should().Be("Zmaj Jovina 12");
        address.City.Should().Be("Novi Sad");
        address.PostalCode.Should().Be("21000");
    }

    [Theory]
    [InlineData(null, "Novi Sad", "21000", "Street is required.")]
    [InlineData("Zmaj Jovina 12", " ", "21000", "City is required.")]
    [InlineData("Zmaj Jovina 12", "Novi Sad", "", "Postal code is required.")]
    public void AddressCreateWithMissingPartThrows(string? street, string? city, string? postalCode, string message)
    {
        var act = () => Address.Create(street, city, postalCode);

        act.Should().Throw<ArgumentException>().WithMessage(message);
    }

    [Fact]
    public void AddressCreateWithTooLongCityThrows()
    {
        var act = () => Address.Create("Ulica 1", new string('c', Address.CityMaxLength + 1), "11000");

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(" novi sad ", "NOVI SAD")]
    [InlineData("Čačak", "ČAČAK")]
    public void NormalizeCityTrimsAndUpperCases(string city, string expected) =>
        Address.NormalizeCity(city).Should().Be(expected);

    [Fact]
    public void OpenDayKeepsItsTimes()
    {
        var hours = DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0));

        hours.IsClosed.Should().BeFalse();
        hours.Opens.Should().Be(new TimeOnly(8, 0));
        hours.Closes.Should().Be(new TimeOnly(16, 0));
    }

    [Theory]
    [InlineData(16, 8)]
    [InlineData(8, 8)]
    public void OpenDayThatDoesNotOpenBeforeItClosesThrows(int opens, int closes)
    {
        var act = () => DailyOpeningHours.Open(DayOfWeek.Tuesday, new TimeOnly(opens, 0), new TimeOnly(closes, 0));

        act.Should().Throw<ArgumentException>().WithMessage("On Tuesday the shop must open before it closes.");
    }

    [Fact]
    public void ClosedDayHasNoTimes()
    {
        var hours = DailyOpeningHours.Closed(DayOfWeek.Sunday);

        hours.IsClosed.Should().BeTrue();
        hours.Opens.Should().BeNull();
        hours.Closes.Should().BeNull();
    }

    [Fact]
    public void UndefinedWeekdayThrows()
    {
        var act = () => DailyOpeningHours.Closed((DayOfWeek)9);

        act.Should().Throw<ArgumentException>();
    }
}
