using AwesomeAssertions;
using Bunit;

namespace MojaMesara.Tests.Blazor.Features.Home;

[Trait("Category", "Blazor")]
public sealed class HomePageTests : BunitContext
{
    [Fact]
    public void HomeRendersTheProductName()
    {
        var cut = Render<global::MojaMesara.UI.Features.Home.Pages.Home>();

        cut.Find("h1").TextContent.Should().Be("MojaMesara");
    }
}
