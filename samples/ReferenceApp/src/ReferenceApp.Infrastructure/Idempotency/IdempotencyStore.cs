using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Infrastructure.Idempotency;

public enum IdempotencyStatus
{
    InProgress = 0,
    Completed = 1,
}

public sealed class IdempotencyRecord
{
    public required string Key { get; set; }

    public required string RequestHash { get; set; }

    public IdempotencyStatus Status { get; set; }

    public int? StatusCode { get; set; }

    public string? ResponseBody { get; set; }

    public string? Location { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasMaxLength(200);
        builder.Property(r => r.RequestHash).HasMaxLength(64);
        builder.Property(r => r.Location).HasMaxLength(500);
        builder.HasIndex(r => r.ExpiresAt);
    }
}

public enum IdempotencyOutcome
{
    Started,
    Replay,
    InProgress,
    KeyReusedWithDifferentRequest,
}

public sealed record IdempotencyBeginResult(IdempotencyOutcome Outcome, IdempotencyRecord? Existing);

// <snippet:api-idempotency-store>
/// <summary>
/// Stores Idempotency-Key + response. The primary key on Key makes concurrent requests with the
/// same key race on INSERT: exactly one wins, the others see InProgress (409) or a replay.
/// </summary>
public sealed class IdempotencyStore(OrderingDbContext db, TimeProvider clock)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);

    public async Task<IdempotencyBeginResult> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var existing = await db.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(r => r.Key == key, cancellationToken);
        if (existing is not null && existing.ExpiresAt <= now)
        {
            await db.IdempotencyRecords.Where(r => r.Key == key).ExecuteDeleteAsync(cancellationToken);
            existing = null;
        }

        if (existing is not null)
        {
            return Classify(existing, requestHash);
        }

        var record = new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            Status = IdempotencyStatus.InProgress,
            CreatedAt = now,
            ExpiresAt = now.Add(Ttl),
        };
        db.IdempotencyRecords.Add(record);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new IdempotencyBeginResult(IdempotencyOutcome.Started, null);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Lost the race to a concurrent request with the same key.
            db.Entry(record).State = EntityState.Detached;
            var winner = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key, cancellationToken);
            return Classify(winner, requestHash);
        }
    }

    public Task CompleteAsync(string key, int statusCode, string? body, string? location, CancellationToken cancellationToken) =>
        db.IdempotencyRecords.Where(r => r.Key == key).ExecuteUpdateAsync(
            s => s.SetProperty(r => r.Status, IdempotencyStatus.Completed)
                .SetProperty(r => r.StatusCode, statusCode)
                .SetProperty(r => r.ResponseBody, body)
                .SetProperty(r => r.Location, location),
            cancellationToken);

    /// <summary>Failed or non-2xx attempts release the key so the client can retry.</summary>
    public Task AbandonAsync(string key, CancellationToken cancellationToken) =>
        db.IdempotencyRecords.Where(r => r.Key == key && r.Status == IdempotencyStatus.InProgress)
            .ExecuteDeleteAsync(cancellationToken);

    private static IdempotencyBeginResult Classify(IdempotencyRecord record, string requestHash)
    {
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return new IdempotencyBeginResult(IdempotencyOutcome.KeyReusedWithDifferentRequest, record);
        }

        return record.Status == IdempotencyStatus.Completed
            ? new IdempotencyBeginResult(IdempotencyOutcome.Replay, record)
            : new IdempotencyBeginResult(IdempotencyOutcome.InProgress, record);
    }

    private static bool IsUniqueViolation(DbUpdateException ex) => ex.InnerException switch
    {
        PostgresException pg => pg.SqlState == PostgresErrorCodes.UniqueViolation,
        SqlException sql => sql.Number is 2627 or 2601,
        _ => false,
    };
}
// </snippet:api-idempotency-store>
