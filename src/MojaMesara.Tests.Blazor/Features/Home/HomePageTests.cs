using AwesomeAssertions;
using Bunit;

namespace MojaMesara.Tests.Blazor.Features.Home;

[Trait("Category", "Blazor")]
public sealed class HomePageTests : UiTestContext
{
    [Fact]
    public void HomeRendersTheHeroHeadline()
    {
        var cut = Render<global::MojaMesara.UI.Features.Home.Pages.Home>();

        cut.Find("h1").TextContent.Should().Be("Sveže meso iz tvoje omiljene mesare");
    }

    [Fact]
    public void ShopOwnerCallToActionPreselectsTheShopOwnerRole()
    {
        var cut = Render<global::MojaMesara.UI.Features.Home.Pages.Home>();

        cut.FindAll("a[href='account/register?role=ShopOwner']").Should().NotBeEmpty();
    }

    [Fact]
    public void FeaturedShopsAreLabelledAsDemoContent()
    {
        var cut = Render<global::MojaMesara.UI.Features.Home.Pages.Home>();

        cut.FindAll(".shop-card").Should().HaveCount(3);
        cut.Find("#izdvojene-naslov").ParentElement!.ParentElement!.TextContent.Should().Contain("Primer prikaza");
    }

    [Fact]
    public void AllLinksAreBaseRelative()
    {
        var cut = Render<global::MojaMesara.UI.Features.Home.Pages.Home>();

        cut.FindAll("a[href]").Select(a => a.GetAttribute("href")).Should().NotContain(href => href!.StartsWith('/'));
    }
}
