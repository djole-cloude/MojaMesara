using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MojaMesara.Infrastructure.Persistence;
using MojaMesara.Infrastructure.Persistence.Extensions;

// Migrations live in this project and are applied only from here, never at API startup.
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddPersistenceLayer(typeof(Program).Assembly.GetName().Name);

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var context = scope.ServiceProvider.GetRequiredService<MojaMesaraDbContext>();

await context.Database.MigrateAsync();

/// <summary>Entry point; also the design-time host for <c>dotnet ef migrations add</c>.</summary>
public partial class Program;
