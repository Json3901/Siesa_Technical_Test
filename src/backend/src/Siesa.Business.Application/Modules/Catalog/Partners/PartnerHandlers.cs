using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Partners;

/// <summary>
/// Generic handlers shared by suppliers and customers. Each module command has a sealed subclass,
/// so the dispatcher still resolves one concrete handler per command.
/// </summary>
public abstract class CreatePartnerHandler<TPartner, TCommand>(
    IRepository<TPartner> partners,
    IPartnerReadService<TPartner> readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<TCommand, PartnerDto>
    where TPartner : BusinessPartner, new()
    where TCommand : ICommand<PartnerDto>, IPartnerInput
{
    public async Task<PartnerDto> HandleAsync(TCommand request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var partner = new TPartner { IsActive = true, CreatedAt = now };
        PartnerRules.Apply(partner, request, now);

        await partners.AddAsync(partner, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // flush inside the transaction to obtain the id

        return (await readService.GetByIdAsync(partner.Id, cancellationToken))!;
    }
}

public abstract class UpdatePartnerHandler<TPartner, TCommand>(
    IRepository<TPartner> partners,
    IPartnerReadService<TPartner> readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<TCommand, PartnerDto>
    where TPartner : BusinessPartner
    where TCommand : ICommand<PartnerDto>, IPartnerUpdate
{
    public async Task<PartnerDto> HandleAsync(TCommand request, CancellationToken cancellationToken)
    {
        var partner = await partners.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(typeof(TPartner).Name, request.Id);

        PartnerRules.Apply(partner, request, clock.GetUtcNow());
        partners.Update(partner);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(partner.Id, cancellationToken))!;
    }
}

/// <summary>Soft activation/deactivation: documents keep their reference intact (HU-02.3, RN-10).</summary>
public abstract class SetPartnerStatusHandler<TPartner, TCommand>(IRepository<TPartner> partners, TimeProvider clock)
    : ICommandHandler<TCommand>
    where TPartner : BusinessPartner
    where TCommand : ICommand, IPartnerStatusChange
{
    public async Task<Unit> HandleAsync(TCommand request, CancellationToken cancellationToken)
    {
        var partner = await partners.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(typeof(TPartner).Name, request.Id);

        partner.IsActive = request.IsActive;
        partner.UpdatedAt = clock.GetUtcNow();
        partners.Update(partner);
        return Unit.Value;
    }
}

public abstract class SearchPartnersHandler<TPartner, TQuery>(IPartnerReadService<TPartner> readService)
    : IQueryHandler<TQuery, IReadOnlyList<PartnerDto>>
    where TPartner : BusinessPartner
    where TQuery : IQuery<IReadOnlyList<PartnerDto>>, IPartnerSearch
{
    public Task<IReadOnlyList<PartnerDto>> HandleAsync(TQuery request, CancellationToken cancellationToken)
        => readService.SearchAsync(request.Search?.Trim(), request.IsActive, cancellationToken);
}

public abstract class GetPartnerByIdHandler<TPartner, TQuery>(IPartnerReadService<TPartner> readService)
    : IQueryHandler<TQuery, PartnerDto>
    where TPartner : BusinessPartner
    where TQuery : IQuery<PartnerDto>, IPartnerById
{
    public async Task<PartnerDto> HandleAsync(TQuery request, CancellationToken cancellationToken)
        => await readService.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(typeof(TPartner).Name, request.Id);
}

public interface IPartnerStatusChange
{
    long Id { get; }

    bool IsActive { get; }
}

public interface IPartnerSearch
{
    string? Search { get; }

    bool? IsActive { get; }
}

public interface IPartnerById
{
    long Id { get; }
}
