using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Zullo.Api.Data;
using Zullo.Api.Services;

namespace Zullo.Api.Tests;

public class RelationTransactionTests
{
    [Fact]
    public async Task PrecanceledBeginLeavesContextReadyForAnotherTransaction()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RelationTransaction.Begin(db, Guid.NewGuid(), Guid.NewGuid(), cancel.Token));
        Assert.Null(db.Database.CurrentTransaction);
        await using var transaction = await RelationTransaction.Begin(db, Guid.NewGuid(), Guid.NewGuid());
        Assert.Same(transaction, db.Database.CurrentTransaction);
    }
}
