using MediaFiles.Application.FilesStorage;
using MediaFiles.Application.Models;
using MediaFiles.Domain.Assets;
using MediaFiles.Domain.VOs;

namespace MediaFiles.Application.Features.Queries.GetCurrentAvatar;

public sealed class GetCurrentAvatarHandler : IQueryHandlerWithResult<MediaAssetInfoDto?, GetCurrentAvatarQuery>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;

    public GetCurrentAvatarHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
    }

    public async Task<Result<MediaAssetInfoDto?, Error>> Handle(
        GetCurrentAvatarQuery query,
        CancellationToken cancellationToken)
    {
        Result<MediaOwner, Error> ownerResult = MediaOwner.Create(query.OwnerContext, query.OwnerId);
        if (ownerResult.IsFailure)
        {
            return ownerResult.Error;
        }

        IReadOnlyList<MediaAsset> avatars = await _mediaAssetRepository.GetReadyAvatarsByOwnerAsync(
                ownerResult.Value.Context,
                ownerResult.Value.EntityId,
                cancellationToken);

        MediaAsset? avatar = avatars.Count > 0 ? avatars[0] : null;

        if (avatar is null)
        {
            return Result.Success<MediaAssetInfoDto?, Error>(null);
        }

        Result<MediaUrl, Error> downloadUrlResult = await _s3Provider.GetDownloadUrlAsync(avatar.RawKey);
        if (downloadUrlResult.IsFailure)
        {
            return downloadUrlResult.Error;
        }

        return new MediaAssetInfoDto(
            avatar.Id,
            avatar.Status.GetDisplayName(),
            avatar.AssetType.GetDisplayName(),
            avatar.CreatedAt,
            avatar.UpdatedAt,
            new FileInfoDto(
                avatar.MediaData.FileName.Name,
                avatar.MediaData.ContentType.Value,
                avatar.MediaData.Size),
            downloadUrlResult.Value.PresignedUrl);
    }
}
