using System.Data;
using System.Data.Common;
using Core.Database;
using CSharpFunctionalExtensions;
using Matches.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchesTransactionManager : ITransactionManager<MatchesModule>
{
    private readonly MatchesDbContext _dbContext;
    private readonly ILogger<TransactionScope> _transactionScopeLogger;
    private readonly ILogger<MatchesTransactionManager> _logger;

    public MatchesTransactionManager(
        MatchesDbContext dbContext,
        ILogger<TransactionScope> transactionScopeLogger,
        ILogger<MatchesTransactionManager> logger)
    {
        _dbContext = dbContext;
        _transactionScopeLogger = transactionScopeLogger;
        _logger = logger;
    }

    public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        DbConnection connection = _dbContext.Database.GetDbConnection();

        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        IDbTransaction transaction = await Task.Run(
            () => connection.BeginTransaction(),
            cancellationToken);

        await _dbContext.Database.UseTransactionAsync((DbTransaction)transaction, cancellationToken);
        _logger.LogDebug("Matches transaction opened");

        return new TransactionScope(transaction, _transactionScopeLogger);
    }

    public async Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int savedEntities = await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Matches persistence saved {SavedEntitiesCount} entities",
                savedEntities);

            return UnitResult.Success<Error>();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Failed to save matches persistence changes");
            return Error.Failure("database.save", "Failed to save changes.").AsCritical();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Matches persistence entered invalid state while saving changes");
            return Error.Failure("database.invalidState", "Database operation failed.").AsCritical();
        }
    }

    public DbConnection GetDbConnection() => _dbContext.Database.GetDbConnection();
}
