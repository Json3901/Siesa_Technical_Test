using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Infrastructure.Persistence.Repositories;

/// <summary>
/// Cancellations lock the document row (<c>FOR UPDATE</c>) before touching stock, so a second
/// cancellation of the same document waits and then sees it already cancelled (design.md §4.4).
/// </summary>
public sealed class PurchaseRepository(BusinessDbContext context) : Repository<Purchase>(context), IPurchaseRepository
{
    public async Task<Purchase?> GetForUpdateAsync(long id, CancellationToken cancellationToken = default)
    {
        var purchase = (await Set.FromSql($"SELECT * FROM purchasing.purchases WHERE id = {id} FOR UPDATE").ToListAsync(cancellationToken))
            .SingleOrDefault();
        if (purchase is not null)
        {
            await Context.Entry(purchase).Collection(document => document.Lines).LoadAsync(cancellationToken);
        }

        return purchase;
    }
}

public sealed class SaleRepository(BusinessDbContext context) : Repository<Sale>(context), ISaleRepository
{
    public async Task<Sale?> GetForUpdateAsync(long id, CancellationToken cancellationToken = default)
    {
        var sale = (await Set.FromSql($"SELECT * FROM sales.sales WHERE id = {id} FOR UPDATE").ToListAsync(cancellationToken))
            .SingleOrDefault();
        if (sale is not null)
        {
            await Context.Entry(sale).Collection(document => document.Lines).LoadAsync(cancellationToken);
        }

        return sale;
    }
}
