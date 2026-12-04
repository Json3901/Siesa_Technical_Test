using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Sales;

internal sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("sales", Schemas.Sales, table =>
        {
            table.HasCheckConstraint("ck_sales_status", EnumCheck.Sql<DocumentStatus>("status"));
            table.HasCheckConstraint("ck_sales_total_amount", "total_amount >= 0");
            table.HasCheckConstraint("ck_sales_cancellation", "(status = 'Cancelled') = (cancelled_at IS NOT NULL)");
        });
        builder.HasKey(sale => sale.Id);
        builder.Property(sale => sale.Id).UseIdentityAlwaysColumn();
        builder.Property(sale => sale.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(sale => sale.TotalAmount).HasPrecision(18, 2);
        builder.Property(sale => sale.CancellationReason).HasMaxLength(500);
        builder.HasIndex(sale => sale.CustomerId);
        builder.HasOne<Customer>().WithMany().HasForeignKey(sale => sale.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(sale => sale.Lines).WithOne().HasForeignKey(line => line.SaleId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SaleLineConfiguration : IEntityTypeConfiguration<SaleLine>
{
    public void Configure(EntityTypeBuilder<SaleLine> builder)
    {
        builder.ToTable("sale_lines", Schemas.Sales, table =>
        {
            table.HasCheckConstraint("ck_sale_lines_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_sale_lines_unit_price", "unit_price >= 0");
            table.HasCheckConstraint("ck_sale_lines_unit_cost_snapshot", "unit_cost_snapshot >= 0");
            table.HasCheckConstraint("ck_sale_lines_line_total", "line_total >= 0");
        });
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).UseIdentityAlwaysColumn();
        builder.Property(line => line.UnitPrice).HasPrecision(18, 2);
        builder.Property(line => line.UnitCostSnapshot).HasPrecision(18, 4);
        builder.Property(line => line.LineTotal).HasPrecision(18, 2);
        builder.HasIndex(line => new { line.SaleId, line.ProductId }).IsUnique();
        builder.HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
