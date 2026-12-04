using Microsoft.EntityFrameworkCore;
using Siesa.Business.Infrastructure.Persistence;

namespace Siesa.Business.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class UnitOfWorkTests(PostgresFixture fixture)
{
    [Fact]
    public async Task BeginAndCommit_OpenAndCloseTheTransaction()
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);

        await unitOfWork.BeginTransactionAsync();
        Assert.True(unitOfWork.HasActiveTransaction);
        Assert.NotNull(context.Database.CurrentTransaction);

        await unitOfWork.CommitAsync();
        Assert.False(unitOfWork.HasActiveTransaction);
        Assert.Null(context.Database.CurrentTransaction);
    }

    [Fact]
    public async Task Rollback_DiscardsChangesMadeInsideTheTransaction()
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS uow_probe (value int)");
        var unitOfWork = new UnitOfWork(context);

        await unitOfWork.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync("INSERT INTO uow_probe VALUES (1)");
        await unitOfWork.RollbackAsync();

        var count = await context.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM uow_probe").SingleAsync();
        Assert.Equal(0, count);
        Assert.False(unitOfWork.HasActiveTransaction);
    }

    [Fact]
    public async Task BeginTransaction_Throws_WhenOneIsAlreadyActive()
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);
        await unitOfWork.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.BeginTransactionAsync());

        await unitOfWork.RollbackAsync();
    }

    [Fact]
    public async Task Commit_Throws_WhenThereIsNoActiveTransaction()
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.CommitAsync());
    }

    [Fact]
    public async Task Rollback_DoesNothing_WhenThereIsNoActiveTransaction()
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);

        await unitOfWork.RollbackAsync();

        Assert.False(unitOfWork.HasActiveTransaction);
    }

    [Fact]
    public async Task SaveChanges_ReturnsZero_WhenNothingChanged()
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);

        Assert.Equal(0, await unitOfWork.SaveChangesAsync());
    }
}
