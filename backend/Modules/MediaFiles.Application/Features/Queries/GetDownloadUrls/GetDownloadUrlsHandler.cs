using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Queries.GetDownloadUrls;

public class GetDownloadUrlsHandler : IQueryHandlerWithResult<IReadOnlyList<string>, GetDownloadUrlsQuery>
{
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<GetDownloadUrlsQuery> _validator;
    private readonly ILogger<GetDownloadUrlsHandler> _logger;

    public GetDownloadUrlsHandler(
        IS3Provider s3Provider,
        ILogger<GetDownloadUrlsHandler> logger,
        IValidator<GetDownloadUrlsQuery> validator)
    {
        _s3Provider = s3Provider;
        _logger = logger;
        _validator = validator;
    }

    public async Task<Result<IReadOnlyList<string>, Error>> Handle(GetDownloadUrlsQuery query, CancellationToken cancellationToken)
    {
        var validatorResult = await _validator.ValidateAsync(query, cancellationToken);
        if (!validatorResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {Query}", query);
            return validatorResult.ToErrors();
        }

        List<StorageKey> storageKeys = [];

        foreach (string path in query.Paths)
        {
            (string bucket, string? prefix, string key) = StorageKeyParser.TryParse(path);

            var storageKey = StorageKey.Create(bucket, prefix, key).Value;

            storageKeys.Add(storageKey);
        }

        var downloadResult = await _s3Provider.GetDownloadUrlsAsync(storageKeys);

        if (downloadResult.IsFailure)
        {
            _logger.LogInformation("Failed generation to download file urls with ids:{DownloadResultValue}", string.Join(", ", downloadResult.Value));
            return downloadResult.Error;
        }

        List<string> urls = downloadResult.Value.Select(m => m.PresignedUrl).ToList();

        _logger.LogInformation("Download file urls was generated with ids:{DownloadResultValue}", string.Join(", ", downloadResult.Value));

        return urls;
    }
}
