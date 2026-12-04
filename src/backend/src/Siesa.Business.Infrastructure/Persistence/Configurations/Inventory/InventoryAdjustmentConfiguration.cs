using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class InventoryAdjustmentConfiguration : IEntityTypeConfiguration<InventoryAdjustment>
{
    public void Configure(EntityTypeBuilder<InventoryAdjustment> builder)
    {
        builder.ToTable("inventory_adjustments", Schemas.Inventory, table =>
        {
            table.HasCheckConstraint("ck_inventory_adjustments_type", EnumCheck.Sql<AdjustmentType>("type"));
            table.HasCheckConstraint("ck_inventory_adjustments_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_inventory_adjustments_unit_cost", "unit_cost >= 0");
            table.HasCheckConstraint("ck_inventory_adjustments_reason", "length(trim(reason)) > 0");
        });
        builder.HasKey(adjustment => adjustment.Id);
        builder.Property(adjustment => adjustment.Id).UseIdentityAlwaysColumn();
        builder.Property(adjustment => adjustment.Type).HasConversion<string>().HasMaxLength(10);
        builder.Property(adjustment => adjustment.UnitCost).HasPrecision(18, 4);
        builder.Property(adjustment => adjustment.Reason).HasMaxLength(500);
        builder.HasIndex(adjustment => adjustment.ProductId);
        builder.HasOne<Product>().WithMany().HasForeignKey(adjustment => adjustment.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
