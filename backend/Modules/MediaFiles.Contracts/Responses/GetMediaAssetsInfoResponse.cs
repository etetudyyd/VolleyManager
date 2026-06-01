using MediaFiles.Contracts.Dtos;

namespace MediaFiles.Contracts.Responses;

public record GetMediaAssetsInfoResponse(IReadOnlyList<MediaAssetsInfoDto> MediaAssets);