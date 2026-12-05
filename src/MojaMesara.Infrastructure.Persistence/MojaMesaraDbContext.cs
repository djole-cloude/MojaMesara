using Microsoft.EntityFrameworkCore;

namespace MojaMesara.Infrastructure.Persistence;

public sealed class MojaMesaraDbContext(DbContextOptions<MojaMesaraDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MojaMesaraDbContext).Assembly);
    }
}
