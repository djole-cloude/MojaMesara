using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.Infrastructure.HttpClients.Extensions;

namespace MojaMesara.Tests.Blazor.ApiClients;

/// <summary>
/// The real Refit client as registered by AddApiClients, talking to a stub handler: catches route,
/// verb and JSON serialization mistakes that substitutes in component tests cannot see.
/// </summary>
[Trait("Category", "Blazor")]
public sealed class AccountApiClientWireTests : IDisposable
{
    private readonly StubHandler _handler = new();
    private readonly ServiceProvider _provider;

    public AccountApiClientWireTests()
    {
        var services = new ServiceCollection();
        services.AddApiClients(new Uri("http://localhost/"));
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _handler));
        _provider = services.BuildServiceProvider();
    }

    private IAccountApiClient Client => _provider.GetRequiredService<IAccountApiClient>();

    [Fact]
    public async Task RegisterPostsCamelCaseJsonToTheRegisterRoute()
    {
        _handler.Respond(HttpStatusCode.OK, "\"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a\"");

        var id = await Client.RegisterAsync(new RegisterRequest { Email = "ana@example.test", Password = "Correct-horse-1", Role = AuthRoles.ShopOwner }, TestContext.Current.CancellationToken);

        id.Should().Be(new Guid("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a"));
        _handler.LastRequest.Should().Be("POST /v1/account/register");
        _handler.LastBody.Should().Contain("\"email\":\"ana@example.test\"").And.Contain("\"role\":\"ShopOwner\"");
    }

    [Fact]
    public async Task LoginPostsCredentialsToTheLoginRoute()
    {
        _handler.Respond(HttpStatusCode.NoContent, string.Empty);

        await Client.LoginAsync(new LoginRequest { Email = "ana@example.test", Password = "Correct-horse-1" }, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("POST /v1/account/login");
        _handler.LastBody.Should().Contain("\"password\":\"Correct-horse-1\"");
    }

    [Fact]
    public async Task GetCurrentUserReadsTheApiShape()
    {
        _handler.Respond(HttpStatusCode.OK, """{"isAuthenticated":true,"userId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","email":"ana@example.test","roles":["Customer"]}""");

        var user = await Client.GetCurrentUserAsync(TestContext.Current.CancellationToken);

        user.IsAuthenticated.Should().BeTrue();
        user.Email.Should().Be("ana@example.test");
        user.Roles.Should().Equal(AuthRoles.Customer);
        _handler.LastRequest.Should().Be("GET /v1/account/me");
    }

    [Fact]
    public async Task LogoutPostsToTheLogoutRoute()
    {
        _handler.Respond(HttpStatusCode.NoContent, string.Empty);

        await Client.LogoutAsync(TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("POST /v1/account/logout");
    }

    public void Dispose() => _provider.Dispose();

    private sealed class StubHandler : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _body = string.Empty;

        public string? LastRequest { get; private set; }

        public string? LastBody { get; private set; }

        public void Respond(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = $"{request.Method} {request.RequestUri!.AbsolutePath}";
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        }
    }
}
