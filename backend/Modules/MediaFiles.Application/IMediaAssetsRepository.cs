using System.Linq.Expressions;

namespace MediaFiles.Application;

public interface IMediaAssetsRepository
{
    Task<Result<Guid, Error>> AddAsync(MediaAsset mediaAsset, CancellationToken cancellationToken);

    Task<Result<MediaAsset, Error>> GetBy(Expression<Func<MediaAsset, bool>> predicate, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MediaAsset>> GetReadyAvatarsByOwnerAsync(
        string ownerContext,
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<UnitResult<Error>> RemoveAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
