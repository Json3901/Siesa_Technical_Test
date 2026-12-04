using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Partners;

// Suppliers (HU-02)

public sealed record CreateSupplierCommand(string Name, string? TaxId, string? Email, string? Phone) : ICommand<PartnerDto>, IPartnerInput;

public sealed record UpdateSupplierCommand(long Id, string Name, string? TaxId, string? Email, string? Phone) : ICommand<PartnerDto>, IPartnerUpdate;

public sealed record SetSupplierStatusCommand(long Id, bool IsActive) : ICommand, IPartnerStatusChange;

public sealed record GetSuppliersQuery(string? Search, bool? IsActive) : IQuery<IReadOnlyList<PartnerDto>>, IPartnerSearch;

public sealed record GetSupplierByIdQuery(long Id) : IQuery<PartnerDto>, IPartnerById;

public sealed class CreateSupplierValidator : PartnerInputValidator<CreateSupplierCommand>;

public sealed class UpdateSupplierValidator : PartnerInputValidator<UpdateSupplierCommand>;

public sealed class CreateSupplierHandler(IRepository<Supplier> partners, IPartnerReadService<Supplier> readService, IUnitOfWork unitOfWork, TimeProvider clock)
    : CreatePartnerHandler<Supplier, CreateSupplierCommand>(partners, readService, unitOfWork, clock);

public sealed class UpdateSupplierHandler(IRepository<Supplier> partners, IPartnerReadService<Supplier> readService, IUnitOfWork unitOfWork, TimeProvider clock)
    : UpdatePartnerHandler<Supplier, UpdateSupplierCommand>(partners, readService, unitOfWork, clock);

public sealed class SetSupplierStatusHandler(IRepository<Supplier> partners, TimeProvider clock)
    : SetPartnerStatusHandler<Supplier, SetSupplierStatusCommand>(partners, clock);

public sealed class GetSuppliersHandler(IPartnerReadService<Supplier> readService)
    : SearchPartnersHandler<Supplier, GetSuppliersQuery>(readService);

public sealed class GetSupplierByIdHandler(IPartnerReadService<Supplier> readService)
    : GetPartnerByIdHandler<Supplier, GetSupplierByIdQuery>(readService);
