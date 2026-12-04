using NSubstitute;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.UnitTests.Modules.Catalog;

public sealed class PartnerHandlerTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedClock _clock = new();

    private static PartnerDto Dto(long id) => new(id, "Name", null, null, null, true, FixedClock.Now, FixedClock.Now);

    [Fact]
    public async Task CreateSupplier_TrimsFields_StoresBlanksAsNull_AndIsActive()
    {
        var repository = Substitute.For<IRepository<Supplier>>();
        var readService = Substitute.For<IPartnerReadService<Supplier>>();
        Supplier? added = null;
        await repository.AddAsync(Arg.Do<Supplier>(supplier => { added = supplier; supplier.Id = 3; }), Arg.Any<CancellationToken>());
        readService.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(Dto(3));

        var result = await new CreateSupplierHandler(repository, readService, _unitOfWork, _clock)
            .HandleAsync(new CreateSupplierCommand("  ACME  ", " 900-1 ", "   ", null), CancellationToken.None);

        Assert.Equal(3, result.Id);
        Assert.NotNull(added);
        Assert.Equal("ACME", added.Name);
        Assert.Equal("900-1", added.TaxId);
        Assert.Null(added.Email);
        Assert.Null(added.Phone);
        Assert.True(added.IsActive);
        Assert.Equal(FixedClock.Now, added.CreatedAt);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateCustomer_UsesTheCustomerRepository()
    {
        var repository = Substitute.For<IRepository<Customer>>();
        var readService = Substitute.For<IPartnerReadService<Customer>>();
        readService.GetByIdAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(Dto(0));

        await new CreateCustomerHandler(repository, readService, _unitOfWork, _clock)
            .HandleAsync(new CreateCustomerCommand("Jane", null, "jane@example.com", "300"), CancellationToken.None);

        await repository.Received(1).AddAsync(
            Arg.Is<Customer>(customer => customer.Email == "jane@example.com" && customer.Phone == "300"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateSupplier_ChangesFields_OrThrowsNotFound()
    {
        var repository = Substitute.For<IRepository<Supplier>>();
        var readService = Substitute.For<IPartnerReadService<Supplier>>();
        var supplier = new Supplier { Id = 5, Name = "Old", TaxId = "1", IsActive = false };
        repository.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(supplier);
        readService.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(Dto(5));
        var handler = new UpdateSupplierHandler(repository, readService, _unitOfWork, _clock);

        await handler.HandleAsync(new UpdateSupplierCommand(5, " New ", "", " a@b.co ", " 1 "), CancellationToken.None);

        Assert.Equal("New", supplier.Name);
        Assert.Null(supplier.TaxId);
        Assert.Equal("a@b.co", supplier.Email);
        Assert.Equal("1", supplier.Phone);
        Assert.False(supplier.IsActive);
        repository.Received(1).Update(supplier);
        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new UpdateSupplierCommand(9, "X", null, null, null), CancellationToken.None));
        Assert.Contains("Supplier '9'", error.Message);
    }

    [Fact]
    public async Task UpdateCustomer_ThrowsNotFound_WithTheCustomerName()
    {
        var handler = new UpdateCustomerHandler(
            Substitute.For<IRepository<Customer>>(), Substitute.For<IPartnerReadService<Customer>>(), _unitOfWork, _clock);

        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new UpdateCustomerCommand(9, "X", null, null, null), CancellationToken.None));
        Assert.Contains("Customer '9'", error.Message);
    }

    [Fact]
    public async Task SetStatus_ChangesTheFlag_ForSuppliersAndCustomers()
    {
        var suppliers = Substitute.For<IRepository<Supplier>>();
        var customers = Substitute.For<IRepository<Customer>>();
        var supplier = new Supplier { Id = 1 };
        var customer = new Customer { Id = 2, IsActive = false };
        suppliers.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(supplier);
        customers.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(customer);

        await new SetSupplierStatusHandler(suppliers, _clock).HandleAsync(new SetSupplierStatusCommand(1, false), CancellationToken.None);
        await new SetCustomerStatusHandler(customers, _clock).HandleAsync(new SetCustomerStatusCommand(2, true), CancellationToken.None);

        Assert.False(supplier.IsActive);
        Assert.True(customer.IsActive);
        Assert.Equal(FixedClock.Now, supplier.UpdatedAt);
        await Assert.ThrowsAsync<NotFoundException>(() => new SetSupplierStatusHandler(suppliers, _clock)
            .HandleAsync(new SetSupplierStatusCommand(99, true), CancellationToken.None));
    }

    [Fact]
    public async Task Queries_DelegateToTheReadService()
    {
        var suppliers = Substitute.For<IPartnerReadService<Supplier>>();
        var customers = Substitute.For<IPartnerReadService<Customer>>();
        IReadOnlyList<PartnerDto> list = [Dto(1)];
        suppliers.SearchAsync("acme", true, Arg.Any<CancellationToken>()).Returns(list);
        customers.SearchAsync(null, null, Arg.Any<CancellationToken>()).Returns(list);
        suppliers.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Dto(1));
        customers.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Dto(1));

        Assert.Same(list, await new GetSuppliersHandler(suppliers).HandleAsync(new GetSuppliersQuery(" acme ", true), CancellationToken.None));
        Assert.Same(list, await new GetCustomersHandler(customers).HandleAsync(new GetCustomersQuery(null, null), CancellationToken.None));
        Assert.Equal(1, (await new GetSupplierByIdHandler(suppliers).HandleAsync(new GetSupplierByIdQuery(1), CancellationToken.None)).Id);
        Assert.Equal(1, (await new GetCustomerByIdHandler(customers).HandleAsync(new GetCustomerByIdQuery(1), CancellationToken.None)).Id);
        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetCustomerByIdHandler(customers).HandleAsync(new GetCustomerByIdQuery(2), CancellationToken.None));
    }

    [Fact]
    public void Validators_RequireAName_AndCheckOptionalFields()
    {
        Assert.True(new CreateSupplierValidator().Validate(new CreateSupplierCommand("ACME", null, null, null)).IsValid);
        Assert.True(new CreateCustomerValidator().Validate(new CreateCustomerCommand("Jane", "1", "jane@example.com", "300")).IsValid);
        Assert.True(new UpdateCustomerValidator().Validate(new UpdateCustomerCommand(1, "Jane", null, "  ", null)).IsValid);

        var blank = new UpdateSupplierValidator().Validate(new UpdateSupplierCommand(1, "   ", null, null, null));
        Assert.Equal("Name is required.", Assert.Single(blank.Errors).ErrorMessage);

        var missing = new CreateSupplierValidator().Validate(new CreateSupplierCommand(null!, null, null, null));
        Assert.Contains(missing.Errors, error => error.PropertyName == "Name");

        var invalid = new CreateCustomerValidator().Validate(new CreateCustomerCommand(
            new string('n', 201), new string('t', 31), "not-an-email", new string('p', 31)));
        Assert.Equal(["Email", "Name", "Phone", "TaxId"], invalid.Errors.Select(error => error.PropertyName).Distinct().Order());
    }
}
