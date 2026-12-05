using MojaMesara.Api.Authentication;
using MojaMesara.Api.Endpoints;
using MojaMesara.Application.Extensions;
using MojaMesara.Infrastructure.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddApplicationLayer();
builder.Services.AddPersistenceLayer();
builder.Services.AddIdentityStores();
builder.Services.AddCookieAuthentication(builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

// The WebAssembly client is served from the same origin, so the session cookie stays SameSite=Strict
// and no CORS is needed. Static files are served before authentication on purpose.
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapEndpoints();
app.MapFallbackToFile("index.html").AllowAnonymous();

await app.RunAsync();

/// <summary>Entry point; public so the integration tests can host the API.</summary>
public partial class Program;
