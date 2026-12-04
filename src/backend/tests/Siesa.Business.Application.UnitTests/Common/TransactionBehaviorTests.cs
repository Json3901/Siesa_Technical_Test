using NSubstitute;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Behaviors;

namespace Siesa.Business.Application.UnitTests.Common;

public sealed class TransactionBehaviorTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task HandleAsync_DoesNotOpenATransaction_ForQueries()
    {
        var behavior = new TransactionBehavior<ReadSomething, int>(_unitOfWork);

        var result = await behavior.HandleAsync(new ReadSomething(), () => Task.FromResult(7), CancellationToken.None);

        Assert.Equal(7, result);
        await _unitOfWork.DidNotReceiveWithAnyArgs().BeginTransactionAsync(default);
    }

    [Fact]
    public async Task HandleAsync_BeginsSavesAndCommits_ForCommands()
    {
        var behavior = new TransactionBehavior<WriteSomething, Unit>(_unitOfWork);

        await behavior.HandleAsync(new WriteSomething(), () => Task.FromResult(Unit.Value), CancellationToken.None);

        Received.InOrder(() =>
        {
            _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>());
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _unitOfWork.CommitAsync(Arg.Any<CancellationToken>());
        });
        await _unitOfWork.DidNotReceiveWithAnyArgs().RollbackAsync(default);
    }

    [Fact]
    public async Task HandleAsync_JoinsTheActiveTransaction_WhenOneIsAlreadyOpen()
    {
        _unitOfWork.HasActiveTransaction.Returns(true);
        var behavior = new TransactionBehavior<WriteSomething, Unit>(_unitOfWork);

        await behavior.HandleAsync(new WriteSomething(), () => Task.FromResult(Unit.Value), CancellationToken.None);

        await _unitOfWork.DidNotReceiveWithAnyArgs().BeginTransactionAsync(default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().CommitAsync(default);
    }

    [Fact]
    public async Task HandleAsync_RollsBackAndRethrows_WhenTheHandlerFails()
    {
        var behavior = new TransactionBehavior<WriteSomething, Unit>(_unitOfWork);

        await Assert.ThrowsAsync<InvalidOperationException>(() => behavior.HandleAsync(
            new WriteSomething(),
            () => throw new InvalidOperationException("boom"),
            CancellationToken.None));

        await _unitOfWork.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().CommitAsync(default);
    }

    private sealed record ReadSomething : IQuery<int>;

    private sealed record WriteSomething : ICommand;
}
