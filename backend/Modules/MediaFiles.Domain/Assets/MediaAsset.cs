using CSharpFunctionalExtensions;
using MediaFiles.Domain.Types;
using MediaFiles.Domain.VOs;
using SharedKernel;

namespace MediaFiles.Domain.Assets;

public abstract class MediaAsset
{
    public Guid Id { get; protected set; }

    public MediaData MediaData { get; protected set; } = null!;

    public AssetType AssetType { get; protected set; }

    public MediaStatus Status { get; protected set; }

    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; protected set; } = DateTime.UtcNow;

    public StorageKey RawKey { get; protected set; } = null!;

    public StorageKey FinalKey { get; protected set; } = null!;

    public MediaOwner Owner { get; protected set; } = null!;

    protected MediaAsset()
    {
    }

    protected MediaAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus status,
        AssetType assetType,
        MediaOwner owner,
        StorageKey rawKey)
    {
        Id = id;
        MediaData = mediaData;
        Status = status;
        AssetType = assetType;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
        Owner = owner;
        RawKey = rawKey;
        FinalKey = rawKey;
    }

    public UnitResult<Error> MarkUploaded(DateTime timestamp)
    {
        if (Status is not MediaStatus.UPLOADING)
            return GeneralErrors.ValueIsInvalid(nameof(Status));

        Status = MediaStatus.UPLOADED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> MarkReady(StorageKey finalKey, DateTime timestamp)
    {
        if (Status is not MediaStatus.UPLOADED)
        {
            return GeneralErrors.ValueIsInvalid(nameof(Status));
        }

        Status = MediaStatus.READY;
        UpdatedAt = timestamp;
        FinalKey = finalKey;

        return UnitResult.Success<Error>();

    }

    public UnitResult<Error> MarkFailed(DateTime timestamp)
    {
        if (Status is not(MediaStatus.UPLOADED or MediaStatus.UPLOADING))
        {
            return GeneralErrors.ValueIsInvalid(nameof(Status));
        }

        Status = MediaStatus.FAILED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();

    }

    public UnitResult<Error> MarkDeleted(DateTime timestamp)
    {
        Status = MediaStatus.DELETED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();
    }

    public static Result<MediaAsset, Error> CreateForUpload(MediaData mediaData,  AssetType assetType, MediaOwner owner)
    {
        var assetId = Guid.CreateVersion7();

        switch (assetType)
        {
            case AssetType.VIDEO:
                var videoResult = VideoAsset.CreateForUpload(assetId, mediaData, owner);
                return videoResult.IsFailure ? videoResult.Error : videoResult.Value;
            case AssetType.PREVIEW:
                var previewResult = PreviewAsset.CreateForUpload(assetId, mediaData, owner);
                return previewResult.IsFailure ? previewResult.Error : previewResult.Value;
            case AssetType.AVATAR:
                var avatarResult = AvatarAsset.CreateForUpload(assetId, mediaData, owner);
                return avatarResult.IsFailure ? avatarResult.Error : avatarResult.Value;
            default:
                throw new ArgumentOutOfRangeException(nameof(assetType), assetType, null);
        }
    }
}

public enum MediaStatus
{
    UPLOADING,
    UPLOADED,
    READY,
    FAILED,
    DELETED,
}
