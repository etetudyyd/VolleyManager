using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Queries.Download;

public class DownloadFileHandler : IQueryHandlerWithResult<string, DownloadFileQuery>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<DownloadFileHandler> _logger;

    public DownloadFileHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider,
        ILogger<DownloadFileHandler> logger)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
        _logger = logger;
    }

    public async Task<Result<string, Error>> Handle(
        DownloadFileQuery query,
        CancellationToken cancellationToken)
    {
        var fileId = query.FileId;
        var mediaAssetResult = await _mediaAssetRepository
            .GetBy(x => x.Id == fileId, cancellationToken);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Failed to find file with id:{FileId}", fileId);
            return mediaAssetResult.Error.ToErrors();
        }

        var mediaAsset = mediaAssetResult.Value;

        var downloadResult = await _s3Provider.DownloadFileAsync(mediaAsset.RawKey, cancellationToken);

        if (downloadResult.IsFailure)
        {
            _logger.LogInformation("Failed download file with id:{FileId}", fileId);
            return downloadResult.Error.ToErrors();
        }

        _logger.LogInformation("Download file with id:{FileId}", fileId);

        return downloadResult.Value;
    }
}
