using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Behaviors;
using Siesa.Business.Application.Common.Exceptions;

namespace Siesa.Business.Application.UnitTests.Common;

public sealed class MoneyTests
{
    [Theory]
    [InlineData(10.005, 10.01)]
    [InlineData(-10.005, -10.01)]
    [InlineData(10.004, 10.00)]
    public void RoundAmount_RoundsHalfAwayFromZero_ToTwoDecimals(decimal value, decimal expected)
        => Assert.Equal(expected, Money.RoundAmount(value));

    [Theory]
    [InlineData(1.23455, 1.2346)]
    [InlineData(1.23454, 1.2345)]
    public void RoundCost_RoundsHalfAwayFromZero_ToFourDecimals(decimal value, decimal expected)
        => Assert.Equal(expected, Money.RoundCost(value));
}

public sealed class ApplicationExceptionTests
{
    [Fact]
    public void NotFoundException_DescribesTheMissingResource()
    {
        var exception = new NotFoundException("Product", 42);

        Assert.Equal("Resource not found", exception.Title);
        Assert.Equal("Product '42' was not found.", exception.Message);
    }

    [Fact]
    public void ValidationException_ExposesTheErrorsPerField()
    {
        var errors = new Dictionary<string, string[]> { ["sku"] = ["SKU is required."] };

        var exception = new ValidationException(errors);

        Assert.Equal("Validation failed", exception.Title);
        Assert.Same(errors, exception.Errors);
    }

    [Fact]
    public void ConflictAndBusinessRuleExceptions_KeepTitleAndMessage()
    {
        var conflict = new ConflictException("Insufficient stock", "Only 2 left.");
        var rule = new BusinessRuleException("Inactive product", "Product is inactive.");

        Assert.Equal(("Insufficient stock", "Only 2 left."), (conflict.Title, conflict.Message));
        Assert.Equal(("Inactive product", "Product is inactive."), (rule.Title, rule.Message));
    }

    [Fact]
    public void Unit_HasASingleValue()
        => Assert.Equal(default, Unit.Value);
}

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_RegistersDispatcherAndBehaviorsInPipelineOrder()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => Substitute.For<IUnitOfWork>());

        services.AddApplication();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDispatcher>());
        var behaviors = scope.ServiceProvider.GetServices<IPipelineBehavior<SampleCommand, Unit>>().ToArray();
        Assert.Collection(
            behaviors,
            first => Assert.IsType<ValidationBehavior<SampleCommand, Unit>>(first),
            second => Assert.IsType<TransactionBehavior<SampleCommand, Unit>>(second));
    }

    [Fact]
    public async Task AddRequestHandlers_RegistersEveryConcreteHandlerOfTheAssembly()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => Substitute.For<IUnitOfWork>());
        services.AddApplication();
        services.AddRequestHandlers(typeof(DependencyInjectionTests).Assembly);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(new SampleCommand());

        Assert.Equal(Unit.Value, result);
        var handler = Assert.Single(scope.ServiceProvider.GetServices<IRequestHandler<SampleCommand, Unit>>());
        Assert.IsType<SampleCommandHandler>(handler);
    }

    public sealed record SampleCommand : ICommand;

    public sealed class SampleCommandHandler : ICommandHandler<SampleCommand>
    {
        public Task<Unit> HandleAsync(SampleCommand request, CancellationToken cancellationToken) => Task.FromResult(Unit.Value);
    }

    public abstract class AbstractHandler : ICommandHandler<SampleCommand>
    {
        public abstract Task<Unit> HandleAsync(SampleCommand request, CancellationToken cancellationToken);
    }
}
