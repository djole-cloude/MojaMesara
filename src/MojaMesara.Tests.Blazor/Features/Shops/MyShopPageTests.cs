using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Shops;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Shops.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Shops;

[Trait("Category", "Blazor")]
public sealed class MyShopPageTests : UiTestContext
{
    private static MyShopDto Existing => new()
    {
        ShopId = Guid.NewGuid(),
        Profile = new SaveShopRequest
        {
            Name = "Mesara Mile",
            Street = "Zmaj Jovina 12",
            City = "Novi Sad",
            PostalCode = "21000",
            OpeningHours = [new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) }],
        },
    };

    [Fact]
    public async Task OwnerWithoutShopGetsTheCreateFormAndSavingCreatesTheShop()
    {
        await GivenNoShopAsync();
        ShopsApi.CreateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>()).Returns(Existing);
        var cut = Render<MyShop>();

        cut.Find(".intro").TextContent.Should().StartWith("Još nemaš mesaru");
        cut.FindAll("tbody tr").Should().HaveCount(7);
        await FillRequiredAsync(cut);
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await ShopsApi.Received(1).CreateMyShopAsync(
            Arg.Is<SaveShopRequest>(r => r.Name == "Nova mesara" && r.OpeningHours.Count == 7),
            Arg.Any<CancellationToken>());
        cut.Find(".success").TextContent.Should().Contain("Sačuvano.");
    }

    [Fact]
    public async Task OwnerWithShopEditsAndSavingUpdatesIt()
    {
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>()).Returns(Existing);
        ShopsApi.UpdateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>()).Returns(Existing);
        var cut = Render<MyShop>();

        cut.Find("#name").GetAttribute("value").Should().Be("Mesara Mile");
        await cut.InvokeAsync(() => cut.Find("#name").Change("Mesara Mile i sinovi"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await ShopsApi.Received(1).UpdateMyShopAsync(Arg.Is<SaveShopRequest>(r => r.Name == "Mesara Mile i sinovi"), Arg.Any<CancellationToken>());
        await ShopsApi.DidNotReceive().CreateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void OwnerWithShopIsLinkedToTheirProducts()
    {
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>()).Returns(Existing);

        var cut = Render<MyShop>();

        cut.Find("a.products-link").GetAttribute("href").Should().Be("my-shop/products");
    }

    [Fact]
    public async Task OwnerWithoutShopSeesNoProductsLink()
    {
        await GivenNoShopAsync();

        var cut = Render<MyShop>();

        cut.FindAll("a.products-link").Should().BeEmpty();
    }

    [Fact]
    public async Task MissingRequiredFieldsAreNotSent()
    {
        await GivenNoShopAsync();
        var cut = Render<MyShop>();

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.FindAll(".validation-message").Select(m => m.TextContent).Should().Contain("Naziv je obavezan.");
        await ShopsApi.DidNotReceive().CreateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ApiRejectionShowsTheServerMessageAndStaysOnTheForm()
    {
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>()).Returns(Existing);
        ShopsApi.UpdateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.BadRequest, "On Monday the shop must open before it closes."));
        var cut = Render<MyShop>();

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".error").TextContent.Should().Be("On Monday the shop must open before it closes.");
        cut.FindAll(".success").Should().BeEmpty();
        cut.Find("button.save").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task UnreachableServerOnSaveShowsAnError()
    {
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>()).Returns(Existing);
        ShopsApi.UpdateMyShopAsync(Arg.Any<SaveShopRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("offline"));
        var cut = Render<MyShop>();

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
    }

    [Fact]
    public async Task LoadFailureShowsAnErrorInsteadOfTheForm()
    {
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.InternalServerError, string.Empty));

        var cut = Render<MyShop>();

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Fallback);
        cut.FindAll("form").Should().BeEmpty();
    }

    private async Task GivenNoShopAsync() =>
        ShopsApi.GetMyShopAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "You have no shop yet."));

    private static async Task FillRequiredAsync(IRenderedComponent<MyShop> cut)
    {
        await cut.InvokeAsync(() => cut.Find("#name").Change("Nova mesara"));
        await cut.InvokeAsync(() => cut.Find("#street").Change("Bulevar 1"));
        await cut.InvokeAsync(() => cut.Find("#city").Change("Beograd"));
        await cut.InvokeAsync(() => cut.Find("#postal-code").Change("11000"));
    }
}
