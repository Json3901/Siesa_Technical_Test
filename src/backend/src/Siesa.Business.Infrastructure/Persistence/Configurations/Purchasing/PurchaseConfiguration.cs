using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Purchasing;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Purchasing;

internal sealed class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("purchases", Schemas.Purchasing, table =>
        {
            table.HasCheckConstraint("ck_purchases_status", EnumCheck.Sql<DocumentStatus>("status"));
            table.HasCheckConstraint("ck_purchases_total_amount", "total_amount >= 0");
            table.HasCheckConstraint("ck_purchases_cancellation", "(status = 'Cancelled') = (cancelled_at IS NOT NULL)");
        });
        builder.HasKey(purchase => purchase.Id);
        builder.Property(purchase => purchase.Id).UseIdentityAlwaysColumn();
        builder.Property(purchase => purchase.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(purchase => purchase.TotalAmount).HasPrecision(18, 2);
        builder.Property(purchase => purchase.CancellationReason).HasMaxLength(500);
        builder.HasIndex(purchase => purchase.SupplierId);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(purchase => purchase.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(purchase => purchase.Lines).WithOne().HasForeignKey(line => line.PurchaseId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PurchaseLineConfiguration : IEntityTypeConfiguration<PurchaseLine>
{
    public void Configure(EntityTypeBuilder<PurchaseLine> builder)
    {
        builder.ToTable("purchase_lines", Schemas.Purchasing, table =>
        {
            table.HasCheckConstraint("ck_purchase_lines_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_purchase_lines_unit_cost", "unit_cost >= 0");
            table.HasCheckConstraint("ck_purchase_lines_line_total", "line_total >= 0");
        });
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).UseIdentityAlwaysColumn();
        builder.Property(line => line.UnitCost).HasPrecision(18, 2);
        builder.Property(line => line.LineTotal).HasPrecision(18, 2);
        builder.HasIndex(line => new { line.PurchaseId, line.ProductId }).IsUnique(); // HU-06.3
        builder.HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
