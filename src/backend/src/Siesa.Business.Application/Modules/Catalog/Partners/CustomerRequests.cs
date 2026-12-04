using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Partners;

// Customers (HU-02)

public sealed record CreateCustomerCommand(string Name, string? TaxId, string? Email, string? Phone) : ICommand<PartnerDto>, IPartnerInput;

public sealed record UpdateCustomerCommand(long Id, string Name, string? TaxId, string? Email, string? Phone) : ICommand<PartnerDto>, IPartnerUpdate;

public sealed record SetCustomerStatusCommand(long Id, bool IsActive) : ICommand, IPartnerStatusChange;

public sealed record GetCustomersQuery(string? Search, bool? IsActive) : IQuery<IReadOnlyList<PartnerDto>>, IPartnerSearch;

public sealed record GetCustomerByIdQuery(long Id) : IQuery<PartnerDto>, IPartnerById;

public sealed class CreateCustomerValidator : PartnerInputValidator<CreateCustomerCommand>;

public sealed class UpdateCustomerValidator : PartnerInputValidator<UpdateCustomerCommand>;

public sealed class CreateCustomerHandler(IRepository<Customer> partners, IPartnerReadService<Customer> readService, IUnitOfWork unitOfWork, TimeProvider clock)
    : CreatePartnerHandler<Customer, CreateCustomerCommand>(partners, readService, unitOfWork, clock);

public sealed class UpdateCustomerHandler(IRepository<Customer> partners, IPartnerReadService<Customer> readService, IUnitOfWork unitOfWork, TimeProvider clock)
    : UpdatePartnerHandler<Customer, UpdateCustomerCommand>(partners, readService, unitOfWork, clock);

public sealed class SetCustomerStatusHandler(IRepository<Customer> partners, TimeProvider clock)
    : SetPartnerStatusHandler<Customer, SetCustomerStatusCommand>(partners, clock);

public sealed class GetCustomersHandler(IPartnerReadService<Customer> readService)
    : SearchPartnersHandler<Customer, GetCustomersQuery>(readService);

public sealed class GetCustomerByIdHandler(IPartnerReadService<Customer> readService)
    : GetPartnerByIdHandler<Customer, GetCustomerByIdQuery>(readService);
