using System.Data.Common;
using Core.Database;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace Tournaments.Infrastructure.Persistence;

public sealed class TournamentsTransactionManager : ITransactionManager
{
    private readonly TournamentsDbContext _dbContext;
    private readonly ILogger<TournamentsTransactionManager> _logger;
    private IDbContextTransaction? _transaction;
    private bool _isCommitted;

    public TournamentsTransactionManager(
        TournamentsDbContext dbContext,
        ILogger<TournamentsTransactionManager> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<UnitResult<Error>> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            _logger.LogDebug("Tournament transaction is already opened");

            return UnitResult.Success<Error>();
        }

        _transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        _logger.LogDebug("Tournament transaction opened");

        return UnitResult.Success<Error>();
    }

    public async Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int savedEntities = await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Tournament persistence saved {SavedEntitiesCount} entities",
                savedEntities);

            return UnitResult.Success<Error>();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Failed to save tournament persistence changes");

            return Error.Failure("database.save", "Failed to save changes.").AsCritical();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Tournament persistence entered invalid state while saving changes");

            return Error.Failure("database.invalidState", "Database operation failed.").AsCritical();
        }
    }

    public async Task<UnitResult<Error>> CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            _logger.LogDebug("No tournament transaction to commit");

            return UnitResult.Success<Error>();
        }

        try
        {
            await _transaction.CommitAsync(cancellationToken);
            _isCommitted = true;

            _logger.LogDebug("Tournament transaction committed");
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "Failed to commit tournament transaction");

            return Error.Failure("database.transaction.commit", "Failed to commit transaction.").AsCritical();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Tournament transaction was invalid during commit");

            return Error.Failure("database.transaction.invalidState", "Failed to commit transaction.").AsCritical();
        }

        return UnitResult.Success<Error>();
    }

    public DbConnection GetDbConnection() => _dbContext.Database.GetDbConnection();

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            if (!_isCommitted)
            {
                try
                {
                    await _transaction.RollbackAsync();
                    _logger.LogDebug("Tournament transaction rolled back during dispose");
                }
                catch (DbException exception)
                {
                    _logger.LogError(exception, "Failed to rollback tournament transaction during dispose");
                }
                catch (InvalidOperationException exception)
                {
                    _logger.LogError(exception, "Tournament transaction was invalid during rollback");
                }
            }

            await _transaction.DisposeAsync();
        }

        await _dbContext.DisposeAsync();
    }
}
