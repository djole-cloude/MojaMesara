using System.Net;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Shops.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Shops;

[Trait("Category", "Blazor")]
public sealed class ShopListPageTests : UiTestContext
{
    private static readonly Guid ShopId = new("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");

    public ShopListPageTests()
    {
        ShopsApi.ListShopsAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ShopSummaryDto>(
                [new ShopSummaryDto { ShopId = ShopId, Name = "Mesara Mile", Street = "Zmaj Jovina 12", City = "Novi Sad", Phone = "021 1" }],
                1, 20, 21));
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void RendersAShopCardLinkingToTheDetailsPage()
    {
        var cut = Render<ShopList>();

        cut.WaitForAssertion(() => cut.FindAll(".shop-card").Should().ContainSingle());
        var link = cut.Find(".shop-card h2 a");
        link.TextContent.Should().Be("Mesara Mile");
        link.GetAttribute("href").Should().Be($"shops/{ShopId}");
        cut.Find("h1").TextContent.Should().Be("Mesare u tvom kraju");
    }

    [Fact]
    public async Task CityAndPageComeFromTheQueryString()
    {
        Navigation.NavigateTo("shops?city=Beograd&page=3");

        var cut = Render<ShopList>();

        await ShopsApi.Received(1).ListShopsAsync("Beograd", 3, Arg.Any<int>(), Arg.Any<CancellationToken>());
        cut.Find("#city").GetAttribute("value").Should().Be("Beograd");
    }

    [Fact]
    public async Task SearchNavigatesToTheFilteredFirstPage()
    {
        var cut = Render<ShopList>();

        await cut.InvokeAsync(() => cut.Find("#city").Change("Novi Sad"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        Navigation.ToBaseRelativePath(Navigation.Uri).Should().Be("shops?city=Novi%20Sad&page=1");
    }

    [Fact]
    public async Task NextPageNavigatesWhenMoreShopsExist()
    {
        var cut = Render<ShopList>();

        cut.Find("button.previous").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => cut.Find("button.next").Click());

        Navigation.ToBaseRelativePath(Navigation.Uri).Should().Be("shops?page=2");
    }

    [Fact]
    public void EmptyResultShowsAMessage()
    {
        ShopsApi.ListShopsAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ShopSummaryDto>([], 1, 20, 0));

        var cut = Render<ShopList>();

        cut.Find(".empty").TextContent.Should().Be("Nema mesara za zadati kriterijum.");
    }

    [Fact]
    public void UnreachableServerShowsAnError()
    {
        ShopsApi.ListShopsAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("offline"));

        var cut = Render<ShopList>();

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
    }

    [Fact]
    public async Task ApiErrorShowsTheServerMessage()
    {
        ShopsApi.ListShopsAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.BadRequest, "Page must be 1 or greater."));

        var cut = Render<ShopList>();

        cut.Find(".error").TextContent.Should().Be("Page must be 1 or greater.");
    }
}
