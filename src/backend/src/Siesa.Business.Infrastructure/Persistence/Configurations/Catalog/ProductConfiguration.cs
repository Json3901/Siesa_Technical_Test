using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Catalog;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", Schemas.Catalog, table =>
        {
            table.HasCheckConstraint("ck_products_sale_price", "sale_price >= 0");
            table.HasCheckConstraint("ck_products_min_stock_threshold", "min_stock_threshold >= 0");
            table.HasCheckConstraint("ck_products_sku_not_blank", "btrim(sku) <> ''");
            table.HasCheckConstraint("ck_products_name_not_blank", "btrim(name) <> ''");
        });
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).UseIdentityAlwaysColumn();
        builder.Property(product => product.Sku).HasMaxLength(50).IsRequired();
        builder.HasIndex(product => product.Sku).IsUnique();
        builder.Property(product => product.Name).HasMaxLength(200).IsRequired();
        builder.Property(product => product.SalePrice).HasPrecision(18, 2);
    }
}
