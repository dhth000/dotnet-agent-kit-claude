using Microsoft.EntityFrameworkCore;

namespace ReferenceApp.Infrastructure.Persistence;

public static class ResilientTransaction
{
    // <snippet:efcore-execution-strategy-transaction>
    /// <summary>
    /// EnableRetryOnFailure cannot retry a user-opened transaction on its own: wrap the whole unit
    /// (begin, work, commit) in the execution strategy so a transient failure replays all of it.
    /// </summary>
    public static async Task ExecuteInTransactionAsync(
        this DbContext db,
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(operation);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await operation(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }
    // </snippet:efcore-execution-strategy-transaction>
}
