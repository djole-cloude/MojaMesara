using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using MojaMesara.Contracts.Account;
using MojaMesara.Tests.Integration.Infrastructure;

namespace MojaMesara.Tests.Integration.Account;

/// <summary>Registration, sign-in, "who am I" and sign-out against a real PostgreSQL database.</summary>
[Trait("Category", "Integration")]
[Collection(DatabaseTestGroup.Name)]
public sealed class AccountFlowTests(PostgresFixture database) : IAsyncDisposable
{
    private const string Password = "Correct-horse-1";

    private readonly ApiFactory _factory = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RegisterThenLoginSignsInWithTheChosenRole()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail();

        (await RegisterAsync(client, email, AuthRoles.ShopOwner)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await LoginAsync(client, email, Password)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var me = await client.GetFromJsonAsync<CurrentUserDto>("/v1/account/me", Ct);
        me!.IsAuthenticated.Should().BeTrue();
        me.Email.Should().Be(email);
        me.Roles.Should().Equal(AuthRoles.ShopOwner);
    }

    [Fact]
    public async Task MeIsAnonymousWithoutSession()
    {
        using var client = _factory.CreateClient();

        var me = await client.GetFromJsonAsync<CurrentUserDto>("/v1/account/me", Ct);

        me!.IsAuthenticated.Should().BeFalse();
        me.UserId.Should().BeNull();
    }

    [Fact]
    public async Task RegisterWithExistingEmailReturnsConflict()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail();
        await RegisterAsync(client, email, AuthRoles.Customer);

        using var response = await RegisterAsync(client, email, AuthRoles.Customer);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RegisterWithRoleOutsideSelfServiceIsRejected()
    {
        using var client = _factory.CreateClient();

        using var response = await RegisterAsync(client, UniqueEmail(), "Administrator");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LoginWithWrongPasswordReturnsUnauthorizedAndNoSession()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail();
        await RegisterAsync(client, email, AuthRoles.Customer);

        using var response = await LoginAsync(client, email, "Wrong-password-1");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetFromJsonAsync<CurrentUserDto>("/v1/account/me", Ct))!.IsAuthenticated.Should().BeFalse();
    }

    [Fact]
    public async Task LoginWithUnknownEmailGivesTheSameAnswerAsAWrongPassword()
    {
        using var client = _factory.CreateClient();

        using var response = await LoginAsync(client, UniqueEmail(), Password);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("Pogrešna email adresa ili lozinka.");
    }

    [Fact]
    public async Task LogoutEndsTheSession()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail();
        await RegisterAsync(client, email, AuthRoles.Customer);
        await LoginAsync(client, email, Password);

        using var response = await client.PostAsync(new Uri("/v1/account/logout", UriKind.Relative), null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<CurrentUserDto>("/v1/account/me", Ct))!.IsAuthenticated.Should().BeFalse();
    }

    [Fact]
    public async Task SessionCookieIsHttpOnlyAndSameSiteStrict()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = false });
        var email = UniqueEmail();
        await RegisterAsync(client, email, AuthRoles.Customer);

        using var response = await LoginAsync(client, email, Password);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("MojaMesara.Auth=", StringComparison.Ordinal));
        cookie.Should().Contain("httponly").And.Contain("samesite=strict");
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.test";

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string role) =>
        client.PostAsJsonAsync("/v1/account/register", new RegisterRequest { Email = email, Password = Password, Role = role }, Ct);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/v1/account/login", new LoginRequest { Email = email, Password = password }, Ct);
}
