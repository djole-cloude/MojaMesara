using System.Security.Claims;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using MojaMesara.Api.Authentication;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Tests.Integration.Authentication;

[Trait("Category", "Integration")]
public sealed class HttpContextCurrentUserTests
{
    private static readonly Guid UserId = new("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");

    [Fact]
    public void AnonymousCallerHasNoUserId()
    {
        var user = CreateUser(new ClaimsPrincipal(new ClaimsIdentity()));

        user.IsAuthenticated.Should().BeFalse();
        user.UserId.Should().BeNull();
    }

    [Fact]
    public void SignedInCallerExposesUserIdFromNameIdentifier()
    {
        var user = CreateUser(SignedIn(new Claim(ClaimTypes.NameIdentifier, UserId.ToString())));

        user.IsAuthenticated.Should().BeTrue();
        user.UserId.Should().Be(UserId);
    }

    [Fact]
    public void SignedInCallerWithoutParsableIdHasNoUserId()
    {
        var user = CreateUser(SignedIn(new Claim(ClaimTypes.NameIdentifier, "not-a-guid")));

        user.UserId.Should().BeNull();
    }

    [Fact]
    public void IsInRoleReflectsRoleClaims()
    {
        var user = CreateUser(SignedIn(new Claim(ClaimTypes.Role, AuthRoles.ShopOwner)));

        user.IsInRole(AuthRoles.ShopOwner).Should().BeTrue();
        user.IsInRole(AuthRoles.Customer).Should().BeFalse();
    }

    [Fact]
    public void AnonymousCallerIsInNoRole()
    {
        var user = CreateUser(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, AuthRoles.ShopOwner)])));

        user.IsInRole(AuthRoles.ShopOwner).Should().BeFalse();
    }

    [Fact]
    public void MissingHttpContextMeansAnonymous()
    {
        var user = new HttpContextCurrentUser(new HttpContextAccessor());

        user.IsAuthenticated.Should().BeFalse();
        user.UserId.Should().BeNull();
    }

    private static ClaimsPrincipal SignedIn(params Claim[] claims) => new(new ClaimsIdentity(claims, "Test"));

    private static HttpContextCurrentUser CreateUser(ClaimsPrincipal principal) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } });
}
