using MediaFiles.Application.FilesStorage;
using MediaFiles.Application.Models;

namespace MediaFiles.Application.Features.Queries.GetMediaAssetInfo;

public class GetMediaAssetInfoHandler : IQueryHandlerWithResult<MediaAssetInfoDto?, GetMediaAssetInfoHandlerQuery>
{
    private readonly IS3Provider _s3Provider;
    private readonly IReadDbContext _readDbContext;

    public GetMediaAssetInfoHandler(
        IS3Provider s3Provider,
        IReadDbContext readDbContext)
    {
        _s3Provider = s3Provider;
        _readDbContext = readDbContext;
    }

    public async Task<Result<MediaAssetInfoDto?, Error>> Handle(
        GetMediaAssetInfoHandlerQuery query,
        CancellationToken cancellationToken)
    {
        var mediaAsset = await _readDbContext.MediaAssetsRead
            .FirstOrDefaultAsync(
                m => m.Id == query.MediaAssetId
                            && m.Status != MediaStatus.DELETED, cancellationToken);

        if (mediaAsset == null)
        {
            return Result.Success<MediaAssetInfoDto?, Error>(null);
        }

        string? url = null;

        if (mediaAsset.Status is MediaStatus.READY)
        {
            (_, bool isFailure, MediaUrl? presignedUrl, Error? error) = await _s3Provider.GetDownloadUrlAsync(mediaAsset.RawKey);
            if (isFailure)
                return error.ToErrors();

            url = presignedUrl.PresignedUrl;
        }

        return new MediaAssetInfoDto(
            query.MediaAssetId,
            mediaAsset.Status.GetDisplayName(),
            mediaAsset.AssetType.GetDisplayName(),
            mediaAsset.CreatedAt,
            mediaAsset.UpdatedAt,
            new FileInfoDto(
                mediaAsset.MediaData.FileName.Name,
                mediaAsset.MediaData.ContentType.Value,
                mediaAsset.MediaData.Size),
            url);
    }
}
