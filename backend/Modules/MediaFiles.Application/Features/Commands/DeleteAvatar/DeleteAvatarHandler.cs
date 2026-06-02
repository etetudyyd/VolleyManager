using MediaFiles.Application.FilesStorage;
using MediaFiles.Domain.Assets;
using MediaFiles.Domain.VOs;

namespace MediaFiles.Application.Features.Commands.DeleteAvatar;

public sealed class DeleteAvatarHandler : ICommandHandler<DeleteAvatarCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IS3Provider _s3Provider;
    private readonly ILogger<DeleteAvatarHandler> _logger;

    public DeleteAvatarHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IS3Provider s3Provider,
        ILogger<DeleteAvatarHandler> logger)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _s3Provider = s3Provider;
        _logger = logger;
    }

    public async Task<UnitResult<Error>> Handle(
        DeleteAvatarCommand command,
        CancellationToken cancellationToken)
    {
        Result<MediaOwner, Error> ownerResult = MediaOwner.Create(command.OwnerContext, command.OwnerId);
        if (ownerResult.IsFailure)
        {
            return ownerResult.Error;
        }

        IReadOnlyList<MediaAsset> avatars = await _mediaAssetRepository.GetReadyAvatarsByOwnerAsync(
            ownerResult.Value.Context,
            ownerResult.Value.EntityId,
            cancellationToken);

        if (avatars.Count == 0)
        {
            return GeneralErrors.NotFound();
        }

        foreach (MediaAsset avatar in avatars)
        {
            Result<string, Error> deleteFileResult = await _s3Provider.DeleteFileAsync(avatar.RawKey, cancellationToken);
            if (deleteFileResult.IsFailure)
            {
                _logger.LogWarning(
                    "Failed to delete avatar object {AvatarId}: {Message}",
                    avatar.Id,
                    deleteFileResult.Error.GetMessage());
            }

            avatar.MarkDeleted(DateTime.UtcNow);
        }

        await _mediaAssetRepository.SaveChangesAsync(cancellationToken);

        return UnitResult.Success<Error>();
    }
}
