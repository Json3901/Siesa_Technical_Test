using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements", Schemas.Inventory, table =>
        {
            table.HasCheckConstraint("ck_stock_movements_movement_type", EnumCheck.Sql<StockMovementType>("movement_type"));
            table.HasCheckConstraint("ck_stock_movements_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_stock_movements_unit_cost", "unit_cost >= 0");
            table.HasCheckConstraint("ck_stock_movements_balance_after", "balance_after >= 0");
            table.HasCheckConstraint("ck_stock_movements_average_cost_after", "average_cost_after >= 0");
            table.HasCheckConstraint("ck_stock_movements_single_source", "num_nonnulls(purchase_id, sale_id, inventory_adjustment_id) = 1");
        });
        builder.HasKey(movement => movement.Id);
        builder.Property(movement => movement.Id).UseIdentityAlwaysColumn();
        builder.Property(movement => movement.MovementType).HasConversion<string>().HasMaxLength(30);
        builder.Property(movement => movement.UnitCost).HasPrecision(18, 4);
        builder.Property(movement => movement.AverageCostAfter).HasPrecision(18, 4);
        builder.HasIndex(movement => new { movement.ProductId, movement.Id });
        builder.HasOne<Product>().WithMany().HasForeignKey(movement => movement.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Purchase>().WithMany().HasForeignKey(movement => movement.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Sale>().WithMany().HasForeignKey(movement => movement.SaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InventoryAdjustment>().WithMany().HasForeignKey(movement => movement.InventoryAdjustmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
