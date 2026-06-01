using System.Data;
using System.Data.Common;
using Core.Database;
using MediaFiles.Contracts;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediaFiles.Infrastructure.Postgres;

public sealed class MediaFilesTransactionManager : ITransactionManager<MediaFilesModule>
{
    private readonly MediaFilesDbContext _dbContext;
    private readonly ILogger<TransactionScope> _transactionScopeLogger;
    private readonly ILogger<MediaFilesTransactionManager> _logger;

    public MediaFilesTransactionManager(
        MediaFilesDbContext dbContext,
        ILogger<TransactionScope> transactionScopeLogger,
        ILogger<MediaFilesTransactionManager> logger)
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
        _logger.LogDebug("MediaFiles transaction opened");

        return new TransactionScope(transaction, _transactionScopeLogger);
    }

    public async Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int savedEntities = await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "MediaFiles persistence saved {SavedEntitiesCount} entities",
                savedEntities);

            return UnitResult.Success<Error>();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Failed to save media files persistence changes");

            return Error.Failure("media_files.database.save", "Failed to save media file changes.").AsCritical();
        }
    }

    public DbConnection GetDbConnection() => _dbContext.Database.GetDbConnection();
}
