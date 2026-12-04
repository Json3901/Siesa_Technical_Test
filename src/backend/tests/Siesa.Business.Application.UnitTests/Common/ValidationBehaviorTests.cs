using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Common.Behaviors;
using ValidationException = Siesa.Business.Application.Common.Exceptions.ValidationException;

namespace Siesa.Business.Application.UnitTests.Common;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task HandleAsync_CallsNext_WhenThereAreNoValidators()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([]);

        var result = await behavior.HandleAsync(new CreateThing("", 0), () => Task.FromResult("ok"), CancellationToken.None);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task HandleAsync_CallsNext_WhenRequestIsValid()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([new CreateThingValidator()]);

        var result = await behavior.HandleAsync(new CreateThing("Laptop", 1), () => Task.FromResult("ok"), CancellationToken.None);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task HandleAsync_ThrowsWithErrorsGroupedByProperty_AndDoesNotCallNext_WhenRequestIsInvalid()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([new CreateThingValidator(), new ExtraQuantityValidator()]);
        var nextCalled = false;

        var exception = await Assert.ThrowsAsync<ValidationException>(() => behavior.HandleAsync(
            new CreateThing("", 0),
            () =>
            {
                nextCalled = true;
                return Task.FromResult("ok");
            },
            CancellationToken.None));

        Assert.False(nextCalled);
        Assert.Equal(["Name is required."], exception.Errors["Name"]);
        Assert.Equal(["Quantity must be greater than 0.", "Quantity must be even."], exception.Errors["Quantity"]);
    }

    private sealed record CreateThing(string Name, int Quantity) : ICommand<string>;

    private sealed class CreateThingValidator : AbstractValidator<CreateThing>
    {
        public CreateThingValidator()
        {
            RuleFor(command => command.Name).NotEmpty().WithMessage("Name is required.");
            RuleFor(command => command.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than 0.");
        }
    }

    private sealed class ExtraQuantityValidator : AbstractValidator<CreateThing>
    {
        public ExtraQuantityValidator()
        {
            RuleFor(command => command.Quantity).Must(quantity => quantity % 2 == 0 && quantity > 0).WithMessage("Quantity must be even.");
        }
    }
}
