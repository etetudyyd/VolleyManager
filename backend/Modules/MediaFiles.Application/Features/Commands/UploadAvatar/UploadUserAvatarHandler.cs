using MediaFiles.Application.Features.Commands.Upload;
using MediaFiles.Application.FilesStorage;
using MediaFiles.Domain.Assets;

namespace MediaFiles.Application.Features.Commands.UploadAvatar;

public class UploadUserAvatarHandler : ICommandHandler<Guid, UploadUserAvatarCommand>
{
    private const string OWNER_CONTEXT = "user";

    private readonly UploadFileHandler _uploadFileHandler;
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<UploadUserAvatarHandler> _logger;

    public UploadUserAvatarHandler(
        UploadFileHandler uploadFileHandler,
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider,
        ILogger<UploadUserAvatarHandler> logger)
    {
        _uploadFileHandler = uploadFileHandler;
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
        _logger = logger;
    }

    public async Task<Result<Guid, Error>> Handle(
        UploadUserAvatarCommand command,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MediaAsset> previousAvatars = await _mediaAssetRepository.GetReadyAvatarsByOwnerAsync(
            OWNER_CONTEXT,
            command.UserId,
            cancellationToken);

        var request = new UploadFileRequest(
            command.FormFile,
            "avatar",
            OWNER_CONTEXT,
            command.UserId);

        Result<Guid, Error> uploadResult = await _uploadFileHandler.Handle(new UploadFileCommand(request), cancellationToken);
        if (uploadResult.IsFailure)
        {
            return uploadResult;
        }

        await DeletePreviousAvatars(previousAvatars, uploadResult.Value, cancellationToken);

        return uploadResult;
    }

    private async Task DeletePreviousAvatars(
        IReadOnlyList<MediaAsset> previousAvatars,
        Guid uploadedAvatarId,
        CancellationToken cancellationToken)
    {
        foreach (MediaAsset previousAvatar in previousAvatars.Where(avatar => avatar.Id != uploadedAvatarId))
        {
            Result<string, Error> deleteFileResult = await _s3Provider.DeleteFileAsync(previousAvatar.RawKey, cancellationToken);
            if (deleteFileResult.IsFailure)
            {
                _logger.LogWarning(
                    "Failed to delete previous user avatar {AvatarId}: {Message}",
                    previousAvatar.Id,
                    deleteFileResult.Error.GetMessage());
            }

            previousAvatar.MarkDeleted(DateTime.UtcNow);
        }

        if (previousAvatars.Count > 0)
        {
            await _mediaAssetRepository.SaveChangesAsync(cancellationToken);
        }
    }
}
