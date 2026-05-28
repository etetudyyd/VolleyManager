using System.Data;
using System.Data.Common;
using Core.Database;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Players.Contracts;
using SharedKernel;

namespace Players.Infrastructure.Persistence;

public sealed class PlayersTransactionManager : ITransactionManager<PlayersModule>
{
    private readonly PlayersDbContext _dbContext;
    private readonly ILogger<TransactionScope> _transactionScopeLogger;
    private readonly ILogger<PlayersTransactionManager> _logger;

    public PlayersTransactionManager(
        PlayersDbContext dbContext,
        ILogger<TransactionScope> transactionScopeLogger,
        ILogger<PlayersTransactionManager> logger)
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
        _logger.LogDebug("Players transaction opened");

        return new TransactionScope(transaction, _transactionScopeLogger);
    }

    public async Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int savedEntities = await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Players persistence saved {SavedEntitiesCount} entities",
                savedEntities);

            return UnitResult.Success<Error>();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Failed to save player persistence changes");

            return Error.Failure("players.database.save", "Failed to save player changes.").AsCritical();
        }
    }

    public DbConnection GetDbConnection() => _dbContext.Database.GetDbConnection();
}
