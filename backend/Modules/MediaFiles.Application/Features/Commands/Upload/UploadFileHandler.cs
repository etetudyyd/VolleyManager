using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Commands.Upload;

public class UploadFileHandler : ICommandHandler<Guid, UploadFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<UploadFileCommand> _validator;
    private readonly ILogger<UploadFileHandler> _logger;

    public UploadFileHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider,
        IValidator<UploadFileCommand> validator,
        ILogger<UploadFileHandler> logger)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
        _validator = validator;
        _logger = logger;
    }

    public async Task<Result<Guid, Error>> Handle(
        UploadFileCommand command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {Command}", command);
            return validationResult.ToErrors();
        }

        var request = command.Request;

        var mediaDataResult = MediaData.Create(
            FileName.Create(request.FormFile.FileName).Value,
            ContentType.Create(request.FormFile.ContentType).Value,
            request.FormFile.Length,
            1);

        if (mediaDataResult.IsFailure)
            return mediaDataResult.Error.ToErrors();

        var mediaData = mediaDataResult.Value;
        var owner = MediaOwner.Create(request.Context, request.ContextId);

        var mediaAssetResult = MediaAsset.CreateForUpload(mediaData, request.AssetType.ToAssetType(), owner.Value);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Failed to create file {FileName}", request.FormFile.Name);
            return mediaAssetResult.Error.ToErrors();
        }

        var mediaAsset = mediaAssetResult.Value;
        var addResult = await _mediaAssetRepository.AddAsync(mediaAsset, cancellationToken);
        if (addResult.IsFailure)
        {
            _logger.LogInformation("Failed to upload file {FileName}", request.FormFile.Name);
            return addResult.Error.ToErrors();
        }

        var uploadResult = await _s3Provider.UploadFileAsync(
            mediaAsset.RawKey,
            request.FormFile.OpenReadStream(),
            mediaData,
            cancellationToken);
        if (uploadResult.IsFailure)
        {
            mediaAsset.MarkFailed(DateTime.UtcNow);
            await _mediaAssetRepository.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Failed to upload file {FileName}", request.FormFile.Name);
            return uploadResult.Error.ToErrors();
        }

        UnitResult<Error> completeUploadResult = mediaAsset switch
        {
            AvatarAsset avatarAsset => avatarAsset.CompleteUpload(DateTime.UtcNow),
            PreviewAsset previewAsset => previewAsset.CompleteUpload(DateTime.UtcNow),
            _ => mediaAsset.MarkUploaded(DateTime.UtcNow),
        };

        if (completeUploadResult.IsFailure)
        {
            return completeUploadResult.Error;
        }

        await _mediaAssetRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Uploaded file {FileName}", request.FormFile.Name);

        return addResult.Value;
    }
}
