namespace MediaFiles.Contracts.Requests;

public record GetMediaAssetsInfoRequest(IReadOnlyList<Guid> MediaAssetIds);