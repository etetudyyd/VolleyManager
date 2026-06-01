using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Commands.Delete;

public class DeleteFileHandler : ICommandHandler<Guid, DeleteFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<DeleteFileHandler> _logger;

    public DeleteFileHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider,
        ILogger<DeleteFileHandler> logger)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
        _logger = logger;
    }

    public async Task<Result<Guid, Error>> Handle(
        DeleteFileCommand command,
        CancellationToken cancellationToken)
    {
        var mediaAssetResult = await _mediaAssetRepository.GetBy(
            x => x.Id == command.FileId,
            cancellationToken);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Can`t find file to delete: {CommandFileId}", command.FileId);
            return mediaAssetResult.Error.ToErrors();
        }

        var mediaAsset = mediaAssetResult.Value;

        var deleteFileResult = await _s3Provider.DeleteFileAsync(mediaAsset.RawKey, cancellationToken);

        if (deleteFileResult.IsFailure)
        {
            _logger.LogInformation("Failed to delete file: {CommandFileId}", command.FileId);
            return deleteFileResult.Error.ToErrors();
        }

        mediaAsset.MarkDeleted(DateTime.UtcNow);

        await _mediaAssetRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted file {FileId}", command.FileId);

        return mediaAsset.Id;
    }
}
