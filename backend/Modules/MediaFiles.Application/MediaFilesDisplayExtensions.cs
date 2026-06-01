namespace MediaFiles.Application;

public static class MediaFilesDisplayExtensions
{
    public static string GetDisplayName(this MediaStatus status) =>
        status switch
        {
            MediaStatus.UPLOADING => "Uploading",
            MediaStatus.UPLOADED => "Uploaded",
            MediaStatus.READY => "Ready",
            MediaStatus.FAILED => "Failed",
            MediaStatus.DELETED => "Deleted",
            _ => status.ToString(),
        };

    public static string GetDisplayName(this AssetType assetType) =>
        assetType switch
        {
            AssetType.VIDEO => "Video",
            AssetType.PREVIEW => "Preview",
            AssetType.AVATAR => "Avatar",
            _ => assetType.ToString(),
        };
}
