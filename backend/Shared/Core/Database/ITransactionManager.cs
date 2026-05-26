using System.Data.Common;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Database;

/// <summary>
/// Manages database transactions and change persistence.
/// Lifetime: Scoped (one instance per request/operation).
///
/// Usage:
/// 1. Auto mode — call SaveChangesAsync() without BeginTransactionAsync().
///    ORM/outbox handles transaction and message flushing automatically.
///
/// 2. Manual mode — call BeginTransactionAsync(), then SaveChangesAsync() one or more times,
///    then CommitTransactionAsync(). Rollback happens automatically on Dispose if not committed.
/// </summary>
public interface ITransactionManager : IAsyncDisposable
{
    Task<UnitResult<Error>> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<UnitResult<Error>> CommitTransactionAsync(CancellationToken cancellationToken = default);

    DbConnection GetDbConnection();
}