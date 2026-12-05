using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Zullo.Api.Data;

namespace Zullo.Api.Services;

public static class RelationTransaction
{
    // Same key as message delivery: serialize changes and sends for this pair.
    public static async Task<IDbContextTransaction> Begin(AppDbContext db, Guid a, Guid b,
        CancellationToken cancellation = default)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellation);
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (db.Database.IsNpgsql())
            {
                // Serialize lifecycle changes without serializing separate conversations.
                foreach (var user in new[] { a, b }.Distinct().OrderBy(id => id))
                    await AccountLifecycleLock.Shared(db, user, cancellation);
                var pair = string.CompareOrdinal(a.ToString(), b.ToString()) < 0 ? $"{a}:{b}" : $"{b}:{a}";
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({pair}, 0))", cancellation);
            }
            return transaction;
        }
        catch
        {
            // No caller owns the transaction until Begin returns successfully.
            // Cancellation/lock failure must release earlier locks and permit
            // this context to start a later independent transaction.
            await transaction.DisposeAsync();
            throw;
        }
    }
}
