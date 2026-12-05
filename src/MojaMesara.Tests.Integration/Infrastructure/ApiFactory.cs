using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MojaMesara.Tests.Integration.Infrastructure;

/// <summary>The API wired to the collection's PostgreSQL container.</summary>
public sealed class ApiFactory(PostgresFixture database) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:MojaMesara", database.ConnectionString);
}
