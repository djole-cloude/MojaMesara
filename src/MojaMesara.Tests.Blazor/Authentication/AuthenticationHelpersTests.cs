using System.Net;
using System.Security.Claims;
using AwesomeAssertions;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.UI.Authentication;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Authentication;

[Trait("Category", "Blazor")]
public sealed class AuthenticationHelpersTests
{
    [Theory]
    [InlineData(null, "./")]
    [InlineData("", "./")]
    [InlineData("orders", "orders")]
    [InlineData("shops/42?tab=products", "shops/42?tab=products")]
    [InlineData("/orders", "./")]
    [InlineData("//evil.example", "./")]
    [InlineData("https://evil.example", "./")]
    [InlineData("javascript:alert(1)", "./")]
    [InlineData("\\\\evil.example", "./")]
    public void LocalUrlAcceptsOnlyBaseRelativePaths(string? returnUrl, string expected)
    {
        LocalUrl.OrHome(returnUrl).Should().Be(expected);
    }

    [Fact]
    public async Task ApiErrorMessagePrefersValidationErrors()
    {
        var exception = await Refit.ApiException.Create(
            new HttpRequestMessage(HttpMethod.Post, new Uri("http://localhost/v1/account/register")),
            HttpMethod.Post,
            new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("""{"title":"Validation","errors":{"Validation":["Passwords must have at least one digit."]}}"""),
            },
            new Refit.RefitSettings());

        ApiErrorMessage.From(exception).Should().Be("Passwords must have at least one digit.");
    }

    [Fact]
    public async Task ApiErrorMessageFallsBackOnNonJsonBody()
    {
        var exception = await Refit.ApiException.Create(
            new HttpRequestMessage(HttpMethod.Get, new Uri("http://localhost/v1/account/me")),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>Bad gateway</html>") },
            new Refit.RefitSettings());

        ApiErrorMessage.From(exception).Should().Be("Nešto nije u redu. Pokušaj ponovo za trenutak.");
    }

    [Fact]
    public async Task StateProviderMapsSignedInUserToClaims()
    {
        var api = Substitute.For<IAccountApiClient>();
        var userId = Guid.NewGuid();
        api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(new CurrentUserDto(true, userId, "ana@example.test", [AuthRoles.ShopOwner]));

        var state = await new ApiAuthenticationStateProvider(api).GetAuthenticationStateAsync();

        state.User.Identity!.IsAuthenticated.Should().BeTrue();
        state.User.Identity.Name.Should().Be("ana@example.test");
        state.User.FindFirst(ClaimTypes.NameIdentifier)!.Value.Should().Be(userId.ToString());
        state.User.IsInRole(AuthRoles.ShopOwner).Should().BeTrue();
    }

    [Fact]
    public async Task StateProviderTreatsAnonymousAnswerAsSignedOut()
    {
        var api = Substitute.For<IAccountApiClient>();
        api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(CurrentUserDto.Anonymous);

        var state = await new ApiAuthenticationStateProvider(api).GetAuthenticationStateAsync();

        state.User.Identity!.IsAuthenticated.Should().BeFalse();
    }

    [Fact]
    public async Task StateProviderTreatsUnreachableApiAsSignedOut()
    {
        var api = Substitute.For<IAccountApiClient>();
        api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("Connection refused"));

        var state = await new ApiAuthenticationStateProvider(api).GetAuthenticationStateAsync();

        state.User.Identity!.IsAuthenticated.Should().BeFalse();
    }
}
