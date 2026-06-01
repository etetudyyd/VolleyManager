using MediaFiles.Application.FilesStorage;
using MediaFiles.Application.Models;

namespace MediaFiles.Application.Features.Queries.GetMediaAssetsInfo;

public class GetMediaAssetsInfoHandler : IQueryHandlerWithResult<GetMediaAssetsInfoResponse, GetMediaAssetsInfoHandlerQuery>
{
    private readonly IS3Provider _s3Provider;
    private readonly IReadDbContext _readDbContext;

    public GetMediaAssetsInfoHandler(
        IS3Provider s3Provider,
        IReadDbContext readDbContext)
    {
        _s3Provider = s3Provider;
        _readDbContext = readDbContext;
    }

    public async Task<Result<GetMediaAssetsInfoResponse, Error>> Handle(
        GetMediaAssetsInfoHandlerQuery query,
        CancellationToken cancellationToken)
    {
        if (!query.Request.MediaAssetIds.Any())
            return new GetMediaAssetsInfoResponse([]);

        List<MediaAsset> mediaAssets = await _readDbContext.MediaAssetsRead
            .Where(m => query.Request.MediaAssetIds.Contains(m.Id)
                        && m.Status != MediaStatus.DELETED)
                            .ToListAsync(cancellationToken);

        var readyMediaAssets = mediaAssets.Where(m => m.Status == MediaStatus.READY).ToList();
        List<StorageKey> storageKeys = readyMediaAssets.Select(s => s.RawKey).ToList();

        (_, bool isFailure, IReadOnlyList<MediaUrl>? mediaUrls, Error? error) = await _s3Provider
            .GetDownloadUrlsAsync(storageKeys);

        if (isFailure)
            return error;

        Dictionary<StorageKey, string> urlsDict = mediaUrls.ToDictionary(url => url.StorageKey, url => url.PresignedUrl);

        var results = new List<MediaAssetsInfoDto>();

        foreach (MediaAsset mediaAsset in mediaAssets)
        {
            string? downloadUrl = null;

            if(urlsDict.TryGetValue(mediaAsset.RawKey, out string? url))
                downloadUrl = url;

            var mediaAssetDto = new MediaAssetsInfoDto(
                    mediaAsset.Id,
                    mediaAsset.Status.GetDisplayName(),
                    downloadUrl);

            results.Add(mediaAssetDto);
        }

        return new GetMediaAssetsInfoResponse(results);
    }
}
