using AwesomeAssertions;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;

namespace MojaMesara.Tests.Unit.Domain.Shops;

[Trait("Category", "Unit")]
public sealed class ShopTests
{
    private static readonly Guid Owner = new("11111111-1111-1111-1111-111111111111");
    private static readonly Address SomeAddress = Address.Create("Zmaj Jovina 12", "Novi Sad", "21000");

    [Fact]
    public void CreateSetsOwnerProfileAndBothInstantsFromNow()
    {
        var shop = Shop.Create(Owner, "  Mesara Kod Mileta ", SomeAddress, "021 123", "Opis", [], ShopTestData.Now);

        shop.OwnerUserId.Should().Be(Owner);
        shop.Name.Should().Be("Mesara Kod Mileta");
        shop.Address.Should().Be(SomeAddress);
        shop.CreatedAt.Should().Be(ShopTestData.Now);
        shop.ChangedAt.Should().Be(ShopTestData.Now);
        shop.Id.Value.Should().NotBeEmpty();
    }

    [Fact]
    public void CreateAlwaysHoldsSevenDaysAndMissingDaysAreClosed()
    {
        var shop = Shop.Create(Owner, "Mesara", SomeAddress, null, null,
            [DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0))], ShopTestData.Now);

        shop.OpeningHours.Should().HaveCount(7);
        shop.OpeningHours.Select(h => h.Day).Should().OnlyHaveUniqueItems();
        shop.OpeningHours.Single(h => h.Day == DayOfWeek.Monday).IsClosed.Should().BeFalse();
        shop.OpeningHours.Where(h => h.Day != DayOfWeek.Monday).Should().OnlyContain(h => h.IsClosed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateWithoutNameThrows(string? name)
    {
        var act = () => Shop.Create(Owner, name, SomeAddress, null, null, [], ShopTestData.Now);

        act.Should().Throw<ArgumentException>().WithMessage("Name is required.");
    }

    [Fact]
    public void CreateWithTooLongNameThrows()
    {
        var act = () => Shop.Create(Owner, new string('a', Shop.NameMaxLength + 1), SomeAddress, null, null, [], ShopTestData.Now);

        act.Should().Throw<ArgumentException>().WithMessage("Name must be at most 200 characters.");
    }

    [Fact]
    public void CreateWithoutOwnerThrows()
    {
        var act = () => Shop.Create(Guid.Empty, "Mesara", SomeAddress, null, null, [], ShopTestData.Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateWithNonUtcInstantThrows()
    {
        var act = () => Shop.Create(Owner, "Mesara", SomeAddress, null, null, [], new DateTimeOffset(2026, 3, 2, 10, 30, 0, TimeSpan.FromHours(1)));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateWithTheSameDayTwiceThrows()
    {
        DailyOpeningHours[] hours =
        [
            DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
            DailyOpeningHours.Closed(DayOfWeek.Monday),
        ];

        var act = () => Shop.Create(Owner, "Mesara", SomeAddress, null, null, hours, ShopTestData.Now);

        act.Should().Throw<ArgumentException>().WithMessage("*Monday more than once*");
    }

    [Fact]
    public void BlankPhoneAndDescriptionAreStoredAsNull()
    {
        var shop = Shop.Create(Owner, "Mesara", SomeAddress, "  ", "", [], ShopTestData.Now);

        shop.Phone.Should().BeNull();
        shop.Description.Should().BeNull();
    }

    [Fact]
    public void ChangeProfileReplacesProfileAndStampsOnlyChangedAt()
    {
        var shop = Shop.Create(Owner, "Mesara", SomeAddress, null, null,
            [DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0))], ShopTestData.Now);
        var later = ShopTestData.Now.AddDays(3);

        shop.ChangeProfile("Nova mesara", Address.Create("Bulevar 1", "Beograd", "11000"), "011 1", null,
            [DailyOpeningHours.Open(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0))], later);

        shop.Name.Should().Be("Nova mesara");
        shop.NormalizedCity.Should().Be("BEOGRAD");
        shop.ChangedAt.Should().Be(later);
        shop.CreatedAt.Should().Be(ShopTestData.Now);
        shop.OpeningHours.Single(h => h.Day == DayOfWeek.Monday).IsClosed.Should().BeTrue();
        shop.OpeningHours.Single(h => h.Day == DayOfWeek.Friday).Opens.Should().Be(new TimeOnly(9, 0));
    }

    [Fact]
    public void ChangeProfileKeepsTheSameSevenDayEntries()
    {
        var shop = Shop.Create(Owner, "Mesara", SomeAddress, null, null, [], ShopTestData.Now);
        var before = shop.OpeningHours.ToArray();

        shop.ChangeProfile("Mesara", SomeAddress, null, null,
            [DailyOpeningHours.Open(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(9, 0))], ShopTestData.Now);

        shop.OpeningHours.Should().Equal(before, (a, b) => ReferenceEquals(a, b));
    }

    [Fact]
    public void InvalidChangeLeavesTheShopUnchanged()
    {
        var shop = Shop.Create(Owner, "Mesara", SomeAddress, "011", null, [], ShopTestData.Now);

        var act = () => shop.ChangeProfile("Druga", SomeAddress, new string('1', Shop.PhoneMaxLength + 1), null, [], ShopTestData.Now.AddDays(1));

        act.Should().Throw<ArgumentException>();
        shop.Name.Should().Be("Mesara");
        shop.Phone.Should().Be("011");
        shop.ChangedAt.Should().Be(ShopTestData.Now);
    }

    [Fact]
    public void RehydrateRestoresStateWithoutRunningInvariants()
    {
        var id = ShopId.FromGuid(Guid.NewGuid());

        var shop = Shop.Rehydrate(b =>
        {
            b.Id = id;
            b.OwnerUserId = Owner;
            b.Name = string.Empty;
            b.Address = SomeAddress;
            b.CreatedAt = ShopTestData.Now;
            b.ChangedAt = ShopTestData.Now;
        });

        shop.Id.Should().Be(id);
        shop.Name.Should().BeEmpty();
        shop.NormalizedCity.Should().Be("NOVI SAD");
        shop.OpeningHours.Should().BeEmpty();
    }
}
