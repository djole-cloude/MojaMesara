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
public sealed class RegisterPageTests : UiTestContext
{
    [Fact]
    public async Task RegistrationAsShopOwnerSignsInAndNavigatesHome()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<Register>();

        await cut.InvokeAsync(() => cut.FindAll("input[type=radio]")[1].Change(AuthRoles.ShopOwner));
        await FillAndSubmitAsync(cut, "mesara@example.test", "Correct-horse-1");

        await AccountApi.Received(1).RegisterAsync(
            Arg.Is<RegisterRequest>(r => r.Email == "mesara@example.test" && r.Role == AuthRoles.ShopOwner),
            Arg.Any<CancellationToken>());
        await AccountApi.Received(1).LoginAsync(Arg.Is<LoginRequest>(r => r.Email == "mesara@example.test"), Arg.Any<CancellationToken>());
        navigation.ToBaseRelativePath(navigation.Uri).Should().BeEmpty();
    }

    [Fact]
    public async Task CustomerIsTheDefaultRole()
    {
        var cut = Render<Register>();

        await FillAndSubmitAsync(cut, "kupac@example.test", "Correct-horse-1");

        await AccountApi.Received(1).RegisterAsync(Arg.Is<RegisterRequest>(r => r.Role == AuthRoles.Customer), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConflictShowsTheApiMessageAndDoesNotSignIn()
    {
        AccountApi.RegisterAsync(Arg.Any<RegisterRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.Conflict, "An account with this email already exists."));
        var cut = Render<Register>();

        await FillAndSubmitAsync(cut, "kupac@example.test", "Correct-horse-1");

        cut.Find(".error").TextContent.Should().Be("An account with this email already exists.");
        await AccountApi.DidNotReceive().LoginAsync(Arg.Any<LoginRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShortPasswordIsNotSent()
    {
        var cut = Render<Register>();

        await FillAndSubmitAsync(cut, "kupac@example.test", "short");

        await AccountApi.DidNotReceive().RegisterAsync(Arg.Any<RegisterRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShopOwnerLinkPreselectsTheShopOwnerRole()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("account/register?role=ShopOwner");
        var cut = Render<Register>();

        await FillAndSubmitAsync(cut, "mesara@example.test", "Correct-horse-1");

        await AccountApi.Received(1).RegisterAsync(Arg.Is<RegisterRequest>(r => r.Role == AuthRoles.ShopOwner), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownRoleInTheLinkFallsBackToCustomer()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("account/register?role=Administrator");
        var cut = Render<Register>();

        await FillAndSubmitAsync(cut, "kupac@example.test", "Correct-horse-1");

        await AccountApi.Received(1).RegisterAsync(Arg.Is<RegisterRequest>(r => r.Role == AuthRoles.Customer), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PasswordCanBeShownAndHiddenAgain()
    {
        var cut = Render<Register>();

        await cut.InvokeAsync(() => cut.Find("button.password-toggle").Click());
        cut.Find("#password").GetAttribute("type").Should().Be("text");

        await cut.InvokeAsync(() => cut.Find("button.password-toggle").Click());
        cut.Find("#password").GetAttribute("type").Should().Be("password");
    }

    private static async Task FillAndSubmitAsync(IRenderedComponent<Register> cut, string email, string password)
    {
        await cut.InvokeAsync(() => cut.Find("#email").Change(email));
        await cut.InvokeAsync(() => cut.Find("#password").Change(password));
        await cut.InvokeAsync(() => cut.Find("form").Submit());
    }
}
