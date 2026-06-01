using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Commands.StartMultipartUpload;

public class StartMultipartUploadFileHandler : ICommandHandler<StartMultipartUploadFileResponse, StartMultipartUploadFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly IChunkSizeCalculator _chunkSizeCalculator;
    private readonly ILogger<StartMultipartUploadFileHandler> _logger;
    private readonly IValidator<StartMultipartUploadFileCommand> _validator;

    public StartMultipartUploadFileHandler(
        IS3Provider s3Provider,
        IMediaAssetsRepository mediaAssetRepository,
        ILogger<StartMultipartUploadFileHandler> logger,
        IValidator<StartMultipartUploadFileCommand> validator,
        IChunkSizeCalculator chunkSizeCalculator)
    {
        _s3Provider = s3Provider;
        _mediaAssetRepository = mediaAssetRepository;
        _logger = logger;
        _validator = validator;
        _chunkSizeCalculator = chunkSizeCalculator;
    }

    public async Task<Result<StartMultipartUploadFileResponse, Error>> Handle(StartMultipartUploadFileCommand command, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {Command}", command);
            return validationResult.ToErrors();
        }

        var request = command.Request;

        var chunkSizeResult = _chunkSizeCalculator
            .Calculate(request.Size);

        if (chunkSizeResult.IsFailure)
        {
            _logger.LogInformation("Invalid chunk size: {ChunkSizeResult}", chunkSizeResult.Error);
            return chunkSizeResult.Error.ToErrors();
        }

        var mediaDataResult = MediaData
            .Create(
                FileName.Create(request.FileName).Value,
                ContentType.Create(request.ContentType).Value,
                chunkSizeResult.Value.ChunkSize,
                chunkSizeResult.Value.TotalChunks);

        if (mediaDataResult.IsFailure)
        {
            _logger.LogInformation("Failed to create media data: {MediaDataResult}", mediaDataResult.Error);
            return mediaDataResult.Error.ToErrors();
        }

        var mediaOwnerResult = MediaOwner
            .Create(request.Context, request.ContextId);

        if (mediaOwnerResult.IsFailure)
        {
            _logger.LogInformation("Failed to create media owner: {MediaOwnerResult}", mediaOwnerResult.Error);
            return mediaOwnerResult.Error.ToErrors();
        }

        var mediaAssetResult = MediaAsset
            .CreateForUpload(mediaDataResult.Value, request.AssetType.ToAssetType(), mediaOwnerResult.Value);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Failed to create media asset: {MediaAssetResult}", mediaAssetResult.Error);
            return mediaAssetResult.Error.ToErrors();
        }

        await _mediaAssetRepository.AddAsync(mediaAssetResult.Value, cancellationToken);

        var startMultipartUploadResult = await _s3Provider
            .StartMultipartUploadAsync(mediaAssetResult.Value.RawKey, mediaAssetResult.Value.MediaData, cancellationToken);

        if (startMultipartUploadResult.IsFailure)
        {
            _logger.LogInformation("Failed to start multipart upload: {MultipartUploadResult}", startMultipartUploadResult.Error);
            return startMultipartUploadResult.Error.ToErrors();
        }

        var generateChunkUploadUrlsResult = await _s3Provider
            .GenerateAllChunkUploadUrls(
                mediaAssetResult.Value.RawKey,
                startMultipartUploadResult.Value,
                chunkSizeResult.Value.TotalChunks,
                cancellationToken);

        if (generateChunkUploadUrlsResult.IsFailure)
        {
            _logger.LogInformation("Failed to generate chunk upload URLs: {GenerateChunkUploadUrlsResult}", generateChunkUploadUrlsResult.Error);
            return generateChunkUploadUrlsResult.Error.ToErrors();
        }

        await _mediaAssetRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Successfully generated media asset: {MediaAsset}", mediaAssetResult.Value);

        return new StartMultipartUploadFileResponse(
            mediaAssetResult.Value.Id,
            startMultipartUploadResult.Value,
            generateChunkUploadUrlsResult.Value,
            chunkSizeResult.Value.ChunkSize);
    }
}
