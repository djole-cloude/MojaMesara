using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .ValueGeneratedNever();

        // Every product belongs to one shop; the shop listing filters on it, so it leads the index.
        builder.Property(p => p.ShopId)
            .HasConversion(id => id.Value, value => new ShopId(value))
            .IsRequired();
        builder.HasOne<Shop>()
            .WithMany()
            .HasForeignKey(p => p.ShopId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.ShopId, p.Category });

        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Product.DescriptionMaxLength);

        // Enums are stored as their numbers; the enum members carry explicit values so they never shift.
        builder.Property(p => p.Category).IsRequired();
        builder.Property(p => p.Unit).IsRequired();

        // RSD with two decimals; the aggregate caps the price far below the column's limit.
        builder.Property(p => p.Price).HasPrecision(10, 2).IsRequired();
        builder.Property(p => p.IsAvailable).IsRequired();

        // Instants: DateTimeOffset maps to timestamptz, which Npgsql writes only with offset zero (invariant business-time).
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.ChangedAt).IsRequired();
    }
}
