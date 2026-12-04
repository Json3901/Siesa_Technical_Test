using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Purchasing;

namespace Siesa.Business.Infrastructure.Persistence.ReadServices;

public sealed class PurchaseReadService(BusinessDbContext context) : IPurchaseReadService
{
    public async Task<PurchaseDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var header = await (
            from purchase in context.Set<Purchase>().AsNoTracking()
            join supplier in context.Set<Supplier>().AsNoTracking() on purchase.SupplierId equals supplier.Id
            where purchase.Id == id
            select new { purchase, supplier.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (header is null)
        {
            return null;
        }

        var lines = await (
            from line in context.Set<PurchaseLine>().AsNoTracking()
            join product in context.Set<Product>().AsNoTracking() on line.ProductId equals product.Id
            where line.PurchaseId == id
            orderby line.Id
            select new PurchaseLineDto(line.ProductId, product.Sku, product.Name, line.Quantity, line.UnitCost, line.LineTotal))
            .ToListAsync(cancellationToken);

        var p = header.purchase;
        return new PurchaseDto(
            p.Id, PurchaseNumbers.Format(p.Id), p.SupplierId, header.Name, p.Status, p.TotalAmount,
            p.CreatedAt, p.CancelledAt, p.CancellationReason, lines);
    }

    public async Task<IReadOnlyList<PurchaseSummaryDto>> SearchAsync(long? supplierId, DocumentStatus? status, CancellationToken cancellationToken = default)
    {
        var query = context.Set<Purchase>().AsNoTracking();
        if (supplierId is not null)
        {
            query = query.Where(purchase => purchase.SupplierId == supplierId);
        }

        if (status is not null)
        {
            query = query.Where(purchase => purchase.Status == status);
        }

        var rows = await (
            from purchase in query
            join supplier in context.Set<Supplier>().AsNoTracking() on purchase.SupplierId equals supplier.Id
            orderby purchase.Id descending
            select new
            {
                purchase.Id,
                purchase.SupplierId,
                supplier.Name,
                purchase.Status,
                purchase.TotalAmount,
                LineCount = purchase.Lines.Count,
                purchase.CreatedAt,
                purchase.CancelledAt,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new PurchaseSummaryDto(
                row.Id, PurchaseNumbers.Format(row.Id), row.SupplierId, row.Name, row.Status, row.TotalAmount, row.LineCount, row.CreatedAt, row.CancelledAt))
            .ToList();
    }
}
