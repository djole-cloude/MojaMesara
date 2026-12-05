using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Infrastructure.Persistence.Identity;

namespace MojaMesara.Infrastructure.Persistence.Configurations;

internal sealed class ShopConfiguration : IEntityTypeConfiguration<Shop>
{
    public void Configure(EntityTypeBuilder<Shop> builder)
    {
        builder.ToTable("Shops");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasConversion(id => id.Value, value => new ShopId(value))
            .ValueGeneratedNever();

        // One shop per shop-owner account in v1; the handler checks first, the index is the backstop.
        builder.HasIndex(s => s.OwnerUserId).IsUnique();
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(s => s.Name).HasMaxLength(Shop.NameMaxLength).IsRequired();
        builder.Property(s => s.Phone).HasMaxLength(Shop.PhoneMaxLength);
        builder.Property(s => s.Description).HasMaxLength(Shop.DescriptionMaxLength);

        builder.ComplexProperty(s => s.Address, address =>
        {
            address.Property(a => a.Street).HasColumnName("Street").HasMaxLength(Address.StreetMaxLength).IsRequired();
            address.Property(a => a.City).HasColumnName("City").HasMaxLength(Address.CityMaxLength).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("PostalCode").HasMaxLength(Address.PostalCodeMaxLength).IsRequired();
        });

        builder.Property(s => s.NormalizedCity).HasMaxLength(Address.CityMaxLength).IsRequired();
        builder.HasIndex(s => s.NormalizedCity);

        // Instants: DateTimeOffset maps to timestamptz, which Npgsql writes only with offset zero (invariant business-time).
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.ChangedAt).IsRequired();

        // Seven rows per shop, keyed by weekday; the root changes their times in place, never replaces them.
        builder.OwnsMany(s => s.OpeningHours, hours =>
        {
            hours.ToTable("ShopOpeningHours");
            hours.WithOwner().HasForeignKey("ShopId");
            hours.HasKey("ShopId", nameof(DailyOpeningHours.Day));
            hours.Property(h => h.Day).ValueGeneratedNever();
            hours.Property(h => h.Opens);
            hours.Property(h => h.Closes);
            hours.Ignore(h => h.IsClosed);
        });
        builder.Navigation(s => s.OpeningHours).HasField("_openingHours");
    }
}
