using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MojaMesara.Infrastructure.Persistence;

namespace MojaMesara.DbMigrator;

/// <summary>
/// Used only by <c>dotnet ef migrations add</c>, which needs the model but never connects. Applying
/// migrations goes through Program with the real connection string.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MojaMesaraDbContext>
{
    private const string DesignTimeConnectionString = "Host=localhost;Database=mojamesara_design";

    public MojaMesaraDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MojaMesaraDbContext>()
            .UseNpgsql(DesignTimeConnectionString, npgsql => npgsql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.GetName().Name))
            .Options;

        return new MojaMesaraDbContext(options);
    }
}
