using System.Data;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace Core.Database;

public sealed class TransactionScope : ITransactionScope
{
    private readonly IDbTransaction _transaction;
    private readonly ILogger<TransactionScope> _logger;

    public TransactionScope(
        IDbTransaction transaction,
        ILogger<TransactionScope> logger)
    {
        _transaction = transaction;
        _logger = logger;
    }

    public UnitResult<Error> Commit(CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        try
        {
            _transaction.Commit();

            return UnitResult.Success<Error>();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to commit transaction");

            return Error.Failure("transaction.commit.failed", "Failed to commit transaction");
        }
    }

    public UnitResult<Error> Rollback(CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        try
        {
            _transaction.Rollback();

            return UnitResult.Success<Error>();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to rollback transaction");

            return Error.Failure("transaction.rollback.failed", "Failed to rollback transaction");
        }
    }

    public void Dispose()
    {
        _transaction.Dispose();
    }
}
