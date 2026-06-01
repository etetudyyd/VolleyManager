namespace MediaFiles.Application.Features.Queries.Download;

public record DownloadFileQuery(Guid FileId) : IQuery;