using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Infrastructure.Persistence;
using Siesa.Business.Infrastructure.Persistence.ReadServices;
using Siesa.Business.Infrastructure.Persistence.Repositories;

namespace Siesa.Business.Infrastructure.Tests.Catalog;

[Collection(PostgresCollection.Name)]
public sealed class PartnerPersistenceTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private async Task<TPartner> InsertAsync<TPartner>(TPartner partner) where TPartner : BusinessPartner
    {
        partner.CreatedAt = Now;
        partner.UpdatedAt = Now;
        await using var context = fixture.CreateContext();
        await new Repository<TPartner>(context).AddAsync(partner);
        await new UnitOfWork(context).SaveChangesAsync();
        return partner;
    }

    [Fact]
    public async Task ReadService_SearchesSuppliersByNameTaxIdOrEmail_AndFiltersByStatus()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var byName = await InsertAsync(new Supplier { Name = $"Acme {marker}", IsActive = true });
        var byTaxId = await InsertAsync(new Supplier { Name = "Tax Co", TaxId = $"T{marker}", IsActive = false });
        var byEmail = await InsertAsync(new Supplier { Name = "Mail Co", Email = $"{marker}@example.com", Phone = "1", IsActive = true });

        await using var context = fixture.CreateContext();
        var service = new PartnerReadService<Supplier>(context);

        var found = await service.SearchAsync(marker.ToUpperInvariant(), null);
        Assert.Equal([byName.Id, byEmail.Id, byTaxId.Id], found.Select(partner => partner.Id)); // ordered by name
        Assert.Equal(byTaxId.Id, Assert.Single(await service.SearchAsync(marker, false)).Id);
        Assert.Equal(2, (await service.SearchAsync(marker, true)).Count);
        Assert.Contains(await service.SearchAsync(null, null), partner => partner.Id == byName.Id);
        Assert.Contains(await service.SearchAsync(" ", true), partner => partner.Id == byEmail.Id);

        var dto = await service.GetByIdAsync(byEmail.Id);
        Assert.Equal("1", dto!.Phone);
        Assert.Null(await service.GetByIdAsync(-1));
    }

    [Fact]
    public async Task Customers_LiveInTheirOwnTable()
    {
        var customer = await InsertAsync(new Customer { Name = "Jane Doe", IsActive = true });

        await using var context = fixture.CreateContext();
        var dto = await new PartnerReadService<Customer>(context).GetByIdAsync(customer.Id);
        Assert.Equal("Jane Doe", dto!.Name);
        Assert.True(dto.IsActive);
    }

    [Fact]
    public async Task Database_RejectsBlankNames()
    {
        await using var context = fixture.CreateContext();
        await new Repository<Customer>(context).AddAsync(new Customer { Name = "  ", CreatedAt = Now, UpdatedAt = Now });

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Contains("ck_customers_name_not_blank", error.Message);
    }

    [Fact]
    public async Task ProductRepository_GetsSeveralProductsById()
    {
        await using var context = fixture.CreateContext();
        var repository = new ProductRepository(context);
        var first = new Product { Sku = $"G-{Guid.NewGuid():N}"[..20], Name = "First", CreatedAt = Now, UpdatedAt = Now };
        var second = new Product { Sku = $"G-{Guid.NewGuid():N}"[..20], Name = "Second", CreatedAt = Now, UpdatedAt = Now };
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await new UnitOfWork(context).SaveChangesAsync();

        var found = await repository.GetByIdsAsync([first.Id, second.Id, -5]);

        Assert.Equal([first.Id, second.Id], found.Select(product => product.Id).Order());
    }
}
