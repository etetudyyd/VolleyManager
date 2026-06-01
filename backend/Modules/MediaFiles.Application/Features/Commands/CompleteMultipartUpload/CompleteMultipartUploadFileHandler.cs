using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Commands.CompleteMultipartUpload;

public class CompleteMultipartUploadFileHandler : ICommandHandler<CompleteMultipartUploadFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<CompleteMultipartUploadFileHandler> _logger;
    private readonly IValidator<CompleteMultipartUploadFileCommand> _validator;

    public CompleteMultipartUploadFileHandler(
        IS3Provider s3Provider,
        IMediaAssetsRepository mediaAssetRepository,
        ILogger<CompleteMultipartUploadFileHandler> logger,
        IValidator<CompleteMultipartUploadFileCommand> validator)
    {
        _s3Provider = s3Provider;
        _mediaAssetRepository = mediaAssetRepository;
        _logger = logger;
        _validator = validator;
    }

    public async Task<UnitResult<Error>> Handle(
        CompleteMultipartUploadFileCommand command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {Command}", command);
            return validationResult.ToErrors();
        }

        var request = command.Request;

        (_, bool isFailure, MediaAsset? mediaAsset, Error? error) = await _mediaAssetRepository
            .GetBy(m => m.Id == request.MediaAssetId, cancellationToken);

        if (isFailure)
        {
            _logger.LogInformation("Can`t find the media asset {MediaAssetId}", request.MediaAssetId);
            return error.ToErrors();
        }

        if (mediaAsset.MediaData.ExpectedChunksCount != request.PartETags.Count)
        {
            return GeneralErrors.ValueIsInvalid("Amount of eTags is not equal to amount of chunks.").ToErrors();
        }

        var completeResult = await _s3Provider.CompleteMultipartUploadAsync(
            mediaAsset.RawKey,
            request.UploadId,
            request.PartETags,
            cancellationToken);

        if (completeResult.IsFailure)
        {
            _logger.LogInformation("Can`t complete uploading the media asset {MediaAssetId}", request.MediaAssetId);
            return completeResult.Error.ToErrors();
        }

        mediaAsset.MarkUploaded(DateTime.UtcNow);

        await _mediaAssetRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Completed uploading the media asset {MediaAssetId}", request.MediaAssetId);

        return UnitResult.Success<Error>();
    }
}
