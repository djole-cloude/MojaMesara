---
title: "Security & Authentication Architecture"
category: "code-review"
tags: [code-review, security, authentication, authorization, owasp]
summary: "Reference for reviewing authentication and authorization code: JWT, cookie and BFF patterns, policy- and resource-based authorization, and OWASP Top 10 defences in ASP.NET Core."
---

# Security & Authentication Architecture

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Theory and review reference for security-sensitive changes. It describes the common ASP.NET Core options; it is **not** a how-to for changing the project's own auth wiring. Which scheme, roles and token handling the project actually uses lives in the overlay (the project's authentication / roles documents) and in [[authorization-layers]]. **Do not change authentication or authorization wiring without an explicit instruction**, and treat any such change as high-risk in triage.

## How It Works

### Authentication Patterns

#### JWT Bearer (API-to-API, SPA)
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://auth.example.com";
        options.Audience = "my-api";
        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),  // Default 5 min is too much
            ValidIssuer = "https://auth.example.com",
            ValidAudience = "my-api"
        };
    });
```

#### Cookie Authentication (Server-rendered, BFF)
```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = true;
    });
```

#### BFF Pattern (Backend for Frontend)
- SPA talks to BFF (same-origin, cookie auth)
- BFF talks to APIs (JWT, server-to-server)
- Tokens never touch the browser
- YARP or Duende.BFF for implementation

### Authorization

#### Policy-Based Authorization
```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"))
    .AddPolicy("CanManageOrders", policy =>
        policy.Requirements.Add(new OrderManagementRequirement()))
    .AddPolicy("SameOrganization", policy =>
        policy.Requirements.Add(new SameOrganizationRequirement()));

// Custom requirement handler
public class OrderManagementHandler(IOrderRepository orders)
    : AuthorizationHandler<OrderManagementRequirement, OrderResource>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderManagementRequirement requirement,
        OrderResource resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (resource.OwnerId.ToString() == userId ||
            context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
        }
    }
}
```

#### Resource-Based Authorization
```csharp
// In an endpoint. `queries` / `commands` stand for the dispatcher of the active
// CQRS module ({{stack.cqrs}}); the endpoint shape follows the {{stack.api}} module.
app.MapPut("/api/orders/{id}", async (
    Guid id, UpdateOrderRequest req,
    IAuthorizationService auth,
    HttpContext httpContext,
    IQueryDispatcher queries, ICommandDispatcher commands, CancellationToken ct) =>
{
    var order = await queries.DispatchAsync(new GetOrderQuery(id), ct);
    var authResult = await auth.AuthorizeAsync(httpContext.User, order, "CanManageOrders");

    if (!authResult.Succeeded)
    {
        return TypedResults.Forbid();
    }

    return (await commands.DispatchAsync(new UpdateOrderCommand(id, req), ct)).ToHttpResult();
});
```

### OWASP Top 10 Defense

#### 1. Injection
```csharp
// SQL: Always parameterized
await _context.Database.ExecuteSqlInterpolatedAsync(
    $"UPDATE Orders SET Status = {status} WHERE Id = {id}");

// Command: Never concatenate user input into shell commands
// LDAP: Use DirectorySearcher with proper escaping
// NoSQL: Use typed queries, never string concatenation
```

#### 2. Broken Authentication
- Password hashing: ASP.NET Core Identity uses PBKDF2 by default. Consider Argon2id.
- Account lockout after N failed attempts
- MFA for privileged operations
- Session invalidation on password change
- Short-lived tokens (15-30 min), refresh token rotation

#### 3. Sensitive Data Exposure
```csharp
// Data Protection API for encryption at rest
builder.Services.AddDataProtection()
    .PersistKeysToAzureBlobStorage(...)
    .ProtectKeysWithAzureKeyVault(...);

// Mask sensitive data in logs
Log.Information("Processing payment for card ending in {CardLast4}",
    card.Number[^4..]);

// Remove sensitive headers
app.Use(async (context, next) =>
{
    context.Response.Headers.Remove("Server");
    context.Response.Headers.Remove("X-Powered-By");
    await next();
});
```

#### 4. XSS Prevention
- ASP.NET Core Razor auto-encodes by default
- `HtmlEncoder.Default.Encode(userInput)` for manual encoding
- Content Security Policy headers
- `HttpOnly`, `Secure`, `SameSite` cookie flags

#### 5. CSRF
- Anti-forgery tokens (automatic in Razor Pages)
- `SameSite=Strict` cookies
- For APIs: Bearer tokens are inherently CSRF-safe

### Secrets Management
```csharp
// Development: User Secrets
// dotnet user-secrets set "ConnectionStrings:Default" "Server=..."

// Production: Azure Key Vault
builder.Configuration.AddAzureKeyVault(
    new Uri("https://myvault.vault.azure.net/"),
    new DefaultAzureCredential());

// Docker: Environment variables
// docker run -e ConnectionStrings__Default="Server=..."

// NEVER: appsettings.json, source code, config files in repo
```

### CORS Configuration
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("Production", policy =>
    {
        policy.WithOrigins("https://app.example.com", "https://admin.example.com")
              .WithMethods("GET", "POST", "PUT", "DELETE")
              .WithHeaders("Content-Type", "Authorization")
              .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
    });
});

// NEVER in production:
// policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
```

### Security Headers Middleware
```csharp
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "0");  // Disabled - use CSP instead
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    context.Response.Headers.Append("Content-Security-Policy",
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'");
    await next();
});
```

## Related Files

- [[authorization-layers]] — where each layer enforces access (API, handler, UI).
- [[code-review]] — the security block of the review checklist.
- [[api-design]] — status codes for 401/403 and ProblemDetails.
- [[serialization]] — deserialization attack surface.
- [[minimal-apis]], [[foreach-conduit]] — endpoint and dispatcher shapes when those modules are active.
