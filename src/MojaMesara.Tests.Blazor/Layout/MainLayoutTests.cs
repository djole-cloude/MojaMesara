using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Account;
using MojaMesara.UI.Layout;

namespace MojaMesara.Tests.Blazor.Layout;

[Trait("Category", "Blazor")]
public sealed class MainLayoutTests : UiTestContext
{
    [Fact]
    public void AnonymousVisitorSeesTheShopListLink()
    {
        var cut = Render<MainLayout>();

        cut.Find("a.nav-shops").TextContent.Should().Be("Mesare");
    }

    [Fact]
    public void AnonymousVisitorDoesNotSeeMyShop()
    {
        var cut = Render<MainLayout>();

        cut.FindAll("a.nav-my-shop").Should().BeEmpty();
    }

    [Fact]
    public void CustomerDoesNotSeeMyShop()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);

        var cut = Render<MainLayout>();

        cut.FindAll("a.nav-my-shop").Should().BeEmpty();
    }

    [Fact]
    public void ShopOwnerSeesMyShop()
    {
        Authorization.SetAuthorized("mesar@example.test");
        Authorization.SetRoles(AuthRoles.ShopOwner);

        var cut = Render<MainLayout>();

        cut.Find("a.nav-my-shop").TextContent.Should().Be("Moja mesara");
    }

    [Fact]
    public void ShopOwnerSeesMyProducts()
    {
        Authorization.SetAuthorized("mesar@example.test");
        Authorization.SetRoles(AuthRoles.ShopOwner);

        var cut = Render<MainLayout>();

        cut.Find("a.nav-my-products").TextContent.Should().Be("Moji proizvodi");
        cut.Find("a.nav-my-products").GetAttribute("href").Should().Be("my-shop/products");
    }

    [Fact]
    public void CustomerDoesNotSeeMyProducts()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);

        var cut = Render<MainLayout>();

        cut.FindAll("a.nav-my-products").Should().BeEmpty();
    }

    [Fact]
    public void NavigationLinksAreBaseRelative()
    {
        Authorization.SetAuthorized("mesar@example.test");
        Authorization.SetRoles(AuthRoles.ShopOwner);

        var cut = Render<MainLayout>();

        var links = cut.FindAll("nav a").Select(a => a.GetAttribute("href")).ToArray();
        links.Should().Contain(["shops", "my-shop"]);
        links.Should().NotContain(href => href!.StartsWith('/'));
    }

    [Fact]
    public void BrandLinksHome()
    {
        var cut = Render<MainLayout>();

        cut.Find("a.brand").GetAttribute("href").Should().Be("./");
    }
}
