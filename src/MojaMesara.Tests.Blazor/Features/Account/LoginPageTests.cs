using System.Net;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Contracts.Account;
using MojaMesara.UI.Features.Account.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Account;

[Trait("Category", "Blazor")]
public sealed class LoginPageTests : UiTestContext
{
    [Fact]
    public async Task ValidCredentialsSignInAndNavigateHome()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<Login>();

        await FillAndSubmitAsync(cut, "ana@example.test", "Correct-horse-1");

        await AccountApi.Received(1).LoginAsync(
            Arg.Is<LoginRequest>(r => r.Email == "ana@example.test" && r.Password == "Correct-horse-1"),
            Arg.Any<CancellationToken>());
        navigation.ToBaseRelativePath(navigation.Uri).Should().BeEmpty();
    }

    [Fact]
    public async Task LocalReturnUrlIsFollowedAfterSignIn()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("account/login?returnUrl=orders");
        var cut = Render<Login>();

        await FillAndSubmitAsync(cut, "ana@example.test", "Correct-horse-1");

        navigation.ToBaseRelativePath(navigation.Uri).Should().Be("orders");
    }

    [Fact]
    public async Task ExternalReturnUrlIsIgnored()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("account/login?returnUrl=https%3A%2F%2Fevil.example");
        var cut = Render<Login>();

        await FillAndSubmitAsync(cut, "ana@example.test", "Correct-horse-1");

        navigation.ToBaseRelativePath(navigation.Uri).Should().BeEmpty();
    }

    [Fact]
    public async Task RejectedCredentialsShowTheApiMessageAndStayOnThePage()
    {
        AccountApi.LoginAsync(Arg.Any<LoginRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.Unauthorized, "Invalid email or password."));
        var cut = Render<Login>();

        await FillAndSubmitAsync(cut, "ana@example.test", "wrong");

        cut.Find(".error").TextContent.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task EmptyFormIsNotSent()
    {
        var cut = Render<Login>();

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await AccountApi.DidNotReceive().LoginAsync(Arg.Any<LoginRequest>(), Arg.Any<CancellationToken>());
        cut.FindAll(".validation-message").Should().NotBeEmpty();
    }

    private static async Task FillAndSubmitAsync(IRenderedComponent<Login> cut, string email, string password)
    {
        await cut.InvokeAsync(() => cut.Find("#email").Change(email));
        await cut.InvokeAsync(() => cut.Find("#password").Change(password));
        await cut.InvokeAsync(() => cut.Find("form").Submit());
    }
}
