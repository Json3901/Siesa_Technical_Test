using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Suppliers and customers share the same columns, each in its own table.</summary>
internal abstract class PartnerConfiguration<TPartner>(string table) : IEntityTypeConfiguration<TPartner>
    where TPartner : BusinessPartner
{
    public void Configure(EntityTypeBuilder<TPartner> builder)
    {
        builder.ToTable(table, Schemas.Catalog, tableBuilder =>
            tableBuilder.HasCheckConstraint($"ck_{table}_name_not_blank", "btrim(name) <> ''"));
        builder.HasKey(partner => partner.Id);
        builder.Property(partner => partner.Id).UseIdentityAlwaysColumn();
        builder.Property(partner => partner.Name).HasMaxLength(200).IsRequired();
        builder.Property(partner => partner.TaxId).HasMaxLength(30);
        builder.Property(partner => partner.Email).HasMaxLength(150);
        builder.Property(partner => partner.Phone).HasMaxLength(30);
    }
}

internal sealed class SupplierConfiguration() : PartnerConfiguration<Supplier>("suppliers");

internal sealed class CustomerConfiguration() : PartnerConfiguration<Customer>("customers");
