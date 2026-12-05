using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Products;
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

        cut.Find("a.nav-my-products").TextContent.Should().Be("Ponuda", "short labels keep the owner header on one line from 56rem");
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

    [Fact]
    public void ShopOwnerSeesTheShopsOrdersButNoBasket()
    {
        Authorization.SetAuthorized("mesar@example.test");
        Authorization.SetRoles(AuthRoles.ShopOwner);

        var cut = Render<MainLayout>();

        cut.Find("a.nav-shop-orders").GetAttribute("href").Should().Be("my-shop/orders");
        cut.Find("a.nav-shop-orders").TextContent.Should().Be("Porudžbine");
        cut.FindAll("a.nav-basket").Should().BeEmpty();
        cut.FindAll("a.nav-my-orders").Should().BeEmpty();
    }

    [Fact]
    public void CustomerSeesMyOrdersAndTheBasket()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);

        var cut = Render<MainLayout>();

        cut.Find("a.nav-my-orders").GetAttribute("href").Should().Be("my-orders");
        cut.Find("a.nav-basket").GetAttribute("href").Should().Be("basket");
        cut.FindAll(".nav-badge").Should().BeEmpty("an empty basket shows no count");
        cut.FindAll("a.nav-shop-orders").Should().BeEmpty();
    }

    [Fact]
    public void AnonymousVisitorSeesNoOrderLinks()
    {
        var cut = Render<MainLayout>();

        cut.FindAll("a.nav-basket").Should().BeEmpty();
        cut.FindAll("a.nav-my-orders").Should().BeEmpty();
        cut.FindAll("a.nav-shop-orders").Should().BeEmpty();
    }

    [Fact]
    public async Task TheBasketBadgeFollowsTheBasket()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);
        var cut = Render<MainLayout>();
        var product = new ProductDto { ProductId = Guid.NewGuid(), ShopId = Guid.NewGuid(), Name = "Biftek", Price = 1m, Unit = ProductUnit.Kilogram };

        await cut.InvokeAsync(() => Basket.Put(product, "Kod Mileta", 1m));

        cut.Find(".nav-badge").TextContent.Should().Be("1 proizvod u korpi");

        await cut.InvokeAsync(() => Basket.Remove(product.ShopId, product.ProductId));

        cut.FindAll(".nav-badge").Should().BeEmpty();
    }
}
