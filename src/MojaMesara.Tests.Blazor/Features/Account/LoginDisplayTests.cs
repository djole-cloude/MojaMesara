using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.UI.Features.Account.Components;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Account;

[Trait("Category", "Blazor")]
public sealed class LoginDisplayTests : UiTestContext
{
    [Fact]
    public void AnonymousUserSeesSignInLink()
    {
        var cut = Render<LoginDisplay>();

        cut.Find("a.login").GetAttribute("href").Should().Be("account/login");
    }

    [Fact]
    public void AnonymousUserSeesRegisterLink()
    {
        var cut = Render<LoginDisplay>();

        cut.Find("a.register").GetAttribute("href").Should().Be("account/register");
    }

    [Fact]
    public void SignedInUserSeesTheirName()
    {
        Authorization.SetAuthorized("ana@example.test");

        var cut = Render<LoginDisplay>();

        cut.Find(".user-name").TextContent.Should().Be("ana@example.test");
        cut.Find(".avatar").TextContent.Should().Be("a");
    }

    [Fact]
    public void SignedInUserDoesNotSeeSignInLink()
    {
        Authorization.SetAuthorized("ana@example.test");

        var cut = Render<LoginDisplay>();

        cut.FindAll("a.login").Should().BeEmpty();
    }

    [Fact]
    public async Task SignOutCallsTheApiAndNavigatesHome()
    {
        Authorization.SetAuthorized("ana@example.test");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("account/login");
        var cut = Render<LoginDisplay>();

        await cut.InvokeAsync(() => cut.Find("button.logout").Click());

        await AccountApi.Received(1).LogoutAsync(Arg.Any<CancellationToken>());
        navigation.ToBaseRelativePath(navigation.Uri).Should().BeEmpty();
    }

    [Fact]
    public async Task FailedSignOutShowsTheErrorAndStaysOnThePage()
    {
        Authorization.SetAuthorized("ana@example.test");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("account/login");
        AccountApi.LogoutAsync(Arg.Any<CancellationToken>()).ThrowsAsync(await ApiExceptions.ProblemAsync(System.Net.HttpStatusCode.InternalServerError, "Server is down."));
        var cut = Render<LoginDisplay>();

        await cut.InvokeAsync(() => cut.Find("button.logout").Click());

        cut.Find(".error").TextContent.Should().Be("Server is down.");
        navigation.ToBaseRelativePath(navigation.Uri).Should().Be("account/login");
    }
}
