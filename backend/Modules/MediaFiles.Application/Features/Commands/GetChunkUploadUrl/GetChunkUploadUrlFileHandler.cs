using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Commands.GetChunkUploadUrl;

public class GetChunkUploadUrlFileHandler : ICommandHandler<GetChunkUploadUrlFileResponse, GetChunkUploadUrlFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<GetChunkUploadUrlFileHandler> _logger;
    private readonly IValidator<GetChunkUploadUrlFileCommand> _validator;

    public GetChunkUploadUrlFileHandler(
        IS3Provider s3Provider,
        IMediaAssetsRepository mediaAssetRepository,
        ILogger<GetChunkUploadUrlFileHandler> logger,
        IValidator<GetChunkUploadUrlFileCommand> validator)
    {
        _s3Provider = s3Provider;
        _mediaAssetRepository = mediaAssetRepository;
        _logger = logger;
        _validator = validator;
    }

    public async Task<Result<GetChunkUploadUrlFileResponse, Error>> Handle(
        GetChunkUploadUrlFileCommand command,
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

        if (request.PartNumber > mediaAsset.MediaData.ExpectedChunksCount)
        {
            _logger.LogInformation("Part number is out of bounds");
            return GeneralErrors.ValueIsInvalid("Part number is out of bounds").ToErrors();
        }

        var generateUrlResult = await _s3Provider
            .GenerateChunkUploadUrl(
                mediaAsset.RawKey,
                request.UploadId,
                request.PartNumber);

        if (generateUrlResult.IsFailure)
        {
            _logger.LogInformation("Can`t generate the url {GenerateUrlResult}", generateUrlResult.Value);
            return generateUrlResult.Error.ToErrors();
        }

        return new GetChunkUploadUrlFileResponse(generateUrlResult.Value, request.PartNumber);
    }
}
