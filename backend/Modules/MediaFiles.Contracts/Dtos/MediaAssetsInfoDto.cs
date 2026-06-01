namespace MediaFiles.Contracts.Dtos;

public record MediaAssetsInfoDto(
    Guid MediaAssetId,
    string Status,
    string? PresignedUrl);