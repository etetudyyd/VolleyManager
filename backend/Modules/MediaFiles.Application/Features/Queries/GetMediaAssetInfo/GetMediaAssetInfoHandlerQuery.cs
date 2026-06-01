namespace MediaFiles.Application.Features.Queries.GetMediaAssetInfo;

public record GetMediaAssetInfoHandlerQuery(Guid MediaAssetId) : IQuery;