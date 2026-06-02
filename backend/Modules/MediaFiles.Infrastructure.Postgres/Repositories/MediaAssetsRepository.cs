using System.Linq.Expressions;
using MediaFiles.Domain.Assets;
using MediaFiles.Domain.Types;
using SharedKernel;

namespace MediaFiles.Infrastructure.Postgres.Repositories;

public class MediaAssetsRepository : IMediaAssetsRepository
{
    private readonly MediaFilesDbContext _dbContext;
    private readonly ILogger<MediaAssetsRepository> _logger;

    public MediaAssetsRepository(MediaFilesDbContext dbContext, ILogger<MediaAssetsRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<Guid, Error>> AddAsync(MediaAsset mediaAsset, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.MediaAssets.AddAsync(mediaAsset, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return mediaAsset.Id;
        }
        catch (Exception ex)
        {
            return GeneralErrors.ValueIsInvalid(ex.Message);
        }
    }

    public async Task<Result<MediaAsset, Error>> GetBy(Expression<Func<MediaAsset, bool>> predicate, CancellationToken cancellationToken = default)
    {
        MediaAsset? mediaAsset = await _dbContext.MediaAssets.FirstOrDefaultAsync(predicate, cancellationToken);

        if (mediaAsset is null)
            return GeneralErrors.NotFound();

        return mediaAsset;
    }

    public async Task<IReadOnlyList<MediaAsset>> GetReadyAvatarsByOwnerAsync(
        string ownerContext,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.MediaAssets
            .Where(mediaAsset =>
                mediaAsset.AssetType == AssetType.AVATAR
                && mediaAsset.Status == MediaStatus.READY
                && mediaAsset.Owner.Context == ownerContext
                && mediaAsset.Owner.EntityId == ownerId)
            .OrderByDescending(mediaAsset => mediaAsset.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<UnitResult<Error>> RemoveAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default)
    {
        try
        {
            _dbContext.MediaAssets.Remove(mediaAsset);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove media asset");
            return GeneralErrors.ValueIsInvalid();
        }

        return UnitResult.Success<Error>();
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save changes of media asset");
        }
    }
}
