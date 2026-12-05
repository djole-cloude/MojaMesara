using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Infrastructure.Persistence.Configurations;

/// <summary>Seeds the self-service roles with fixed ids so every database has the same rows.</summary>
internal sealed class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    internal static readonly Guid ShopOwnerRoleId = new("6f1d8a52-2a3c-4b8e-9b61-0c3f1e7a4d01");
    internal static readonly Guid CustomerRoleId = new("6f1d8a52-2a3c-4b8e-9b61-0c3f1e7a4d02");

    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        // Fixed concurrency stamps: a generated value would change the seed data on every migration.
        builder.HasData(
            new IdentityRole<Guid>
            {
                Id = ShopOwnerRoleId,
                Name = AuthRoles.ShopOwner,
                NormalizedName = AuthRoles.ShopOwner.ToUpperInvariant(),
                ConcurrencyStamp = "8a0f4c0e-shop-owner",
            },
            new IdentityRole<Guid>
            {
                Id = CustomerRoleId,
                Name = AuthRoles.Customer,
                NormalizedName = AuthRoles.Customer.ToUpperInvariant(),
                ConcurrencyStamp = "8a0f4c0e-customer",
            });
    }
}
