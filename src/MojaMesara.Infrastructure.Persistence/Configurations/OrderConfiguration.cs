using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Infrastructure.Persistence.Identity;

namespace MojaMesara.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id)
            .HasConversion(id => id.Value, value => new OrderId(value))
            .ValueGeneratedNever();

        // The customer's list filters on the customer, the shop's list on shop and status, both newest pickup first.
        builder.Property(o => o.CustomerUserId).IsRequired();
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(o => o.CustomerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(o => new { o.CustomerUserId, o.PickupAt });

        builder.Property(o => o.ShopId)
            .HasConversion(id => id.Value, value => new ShopId(value))
            .IsRequired();
        builder.HasOne<Shop>()
            .WithMany()
            .HasForeignKey(o => o.ShopId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(o => new { o.ShopId, o.Status, o.PickupAt });

        builder.Property(o => o.ShopName).HasMaxLength(Shop.NameMaxLength).IsRequired();
        builder.Property(o => o.Note).HasMaxLength(Order.NoteMaxLength);
        builder.Property(o => o.Status).IsRequired();

        // RSD with two decimals, like product prices; Order.MaxTotal keeps every total inside the column.
        builder.Property(o => o.Total).HasPrecision(10, 2).IsRequired();

        // Instants: DateTimeOffset maps to timestamptz, which Npgsql writes only with offset zero (invariant business-time).
        builder.Property(o => o.PickupAt).IsRequired();
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.ChangedAt).IsRequired();

        // Lines are a copy of the product at order time. ProductId is a plain column on purpose: no foreign key, so
        // a product can still be deleted from the catalog while its orders keep their lines.
        builder.OwnsMany(o => o.Lines, lines =>
        {
            lines.ToTable("OrderLines");
            lines.WithOwner().HasForeignKey("OrderId");
            lines.HasKey("OrderId", nameof(OrderLine.LineNumber));
            lines.Property(l => l.LineNumber).ValueGeneratedNever();
            lines.Property(l => l.ProductId)
                .HasConversion(id => id.Value, value => new ProductId(value))
                .IsRequired();
            lines.Property(l => l.ProductName).HasMaxLength(Product.NameMaxLength).IsRequired();
            lines.Property(l => l.Unit).IsRequired();
            lines.Property(l => l.UnitPrice).HasPrecision(10, 2).IsRequired();

            // Up to OrderLine.MaxQuantity (100) with one decimal for kilograms.
            lines.Property(l => l.Quantity).HasPrecision(5, 1).IsRequired();
            lines.Property(l => l.LineTotal).HasPrecision(10, 2).IsRequired();
        });
        builder.Navigation(o => o.Lines).HasField("_lines");
    }
}
