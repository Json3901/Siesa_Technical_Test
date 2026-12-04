using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class ProductStockConfiguration : IEntityTypeConfiguration<ProductStock>
{
    public void Configure(EntityTypeBuilder<ProductStock> builder)
    {
        builder.ToTable("product_stocks", Schemas.Inventory, table =>
        {
            table.HasCheckConstraint("ck_product_stocks_current_stock", "current_stock >= 0");
            table.HasCheckConstraint("ck_product_stocks_average_cost", "average_cost >= 0");
        });
        builder.HasKey(stock => stock.Id);
        builder.Property(stock => stock.Id).HasColumnName("product_id").ValueGeneratedNever();
        builder.Property(stock => stock.AverageCost).HasPrecision(18, 4);
        builder.HasOne<Product>().WithOne().HasForeignKey<ProductStock>(stock => stock.Id).OnDelete(DeleteBehavior.Restrict);
    }
}
