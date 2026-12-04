using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Infrastructure.Persistence.ReadServices;

public sealed class PartnerReadService<TPartner>(BusinessDbContext context) : IPartnerReadService<TPartner>
    where TPartner : BusinessPartner
{
    public Task<PartnerDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Project(context.Set<TPartner>().Where(partner => partner.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PartnerDto>> SearchAsync(string? search, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = context.Set<TPartner>().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(partner => EF.Functions.ILike(partner.Name, pattern)
                || (partner.TaxId != null && EF.Functions.ILike(partner.TaxId, pattern))
                || (partner.Email != null && EF.Functions.ILike(partner.Email, pattern)));
        }

        if (isActive is not null)
        {
            query = query.Where(partner => partner.IsActive == isActive);
        }

        return await Project(query.OrderBy(partner => partner.Name).ThenBy(partner => partner.Id)).ToListAsync(cancellationToken);
    }

    private static IQueryable<PartnerDto> Project(IQueryable<TPartner> partners)
        => partners.AsNoTracking().Select(partner => new PartnerDto(
            partner.Id, partner.Name, partner.TaxId, partner.Email, partner.Phone, partner.IsActive, partner.CreatedAt, partner.UpdatedAt));
}
