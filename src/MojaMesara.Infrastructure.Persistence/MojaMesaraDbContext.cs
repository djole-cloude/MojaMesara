using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MojaMesara.Infrastructure.Persistence.Identity;

namespace MojaMesara.Infrastructure.Persistence;

public sealed class MojaMesaraDbContext(DbContextOptions<MojaMesaraDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MojaMesaraDbContext).Assembly);
    }
}
