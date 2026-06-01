namespace MediaFiles.Application.Features.Queries.GetDownloadUrls;

public record GetDownloadUrlsQuery(IReadOnlyList<string> Paths) : IQuery;
