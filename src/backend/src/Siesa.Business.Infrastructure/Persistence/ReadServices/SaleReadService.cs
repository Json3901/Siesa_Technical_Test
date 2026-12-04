using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Infrastructure.Persistence.ReadServices;

public sealed class SaleReadService(BusinessDbContext context) : ISaleReadService
{
    public async Task<SaleDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var header = await (
            from sale in context.Set<Sale>().AsNoTracking()
            join customer in context.Set<Customer>().AsNoTracking() on sale.CustomerId equals customer.Id
            where sale.Id == id
            select new { sale, customer.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (header is null)
        {
            return null;
        }

        // Prices and costs come from the line (frozen, RN-06), never from the current catalog.
        var lines = await (
            from line in context.Set<SaleLine>().AsNoTracking()
            join product in context.Set<Product>().AsNoTracking() on line.ProductId equals product.Id
            where line.SaleId == id
            orderby line.Id
            select new SaleLineDto(line.ProductId, product.Sku, product.Name, line.Quantity, line.UnitPrice, line.UnitCostSnapshot, line.LineTotal))
            .ToListAsync(cancellationToken);

        var s = header.sale;
        return new SaleDto(
            s.Id, SaleNumbers.Format(s.Id), s.CustomerId, header.Name, s.Status, s.TotalAmount,
            s.CreatedAt, s.CancelledAt, s.CancellationReason, lines);
    }

    public async Task<IReadOnlyList<SaleSummaryDto>> SearchAsync(long? customerId, DocumentStatus? status, CancellationToken cancellationToken = default)
    {
        var query = context.Set<Sale>().AsNoTracking();
        if (customerId is not null)
        {
            query = query.Where(sale => sale.CustomerId == customerId);
        }

        if (status is not null)
        {
            query = query.Where(sale => sale.Status == status);
        }

        var rows = await (
            from sale in query
            join customer in context.Set<Customer>().AsNoTracking() on sale.CustomerId equals customer.Id
            orderby sale.Id descending
            select new
            {
                sale.Id,
                sale.CustomerId,
                customer.Name,
                sale.Status,
                sale.TotalAmount,
                LineCount = sale.Lines.Count,
                sale.CreatedAt,
                sale.CancelledAt,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new SaleSummaryDto(
                row.Id, SaleNumbers.Format(row.Id), row.CustomerId, row.Name, row.Status, row.TotalAmount, row.LineCount, row.CreatedAt, row.CancelledAt))
            .ToList();
    }
}
