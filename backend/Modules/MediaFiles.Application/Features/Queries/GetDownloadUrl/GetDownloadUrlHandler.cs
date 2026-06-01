using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Queries.GetDownloadUrl;

public class GetDownloadUrlHandler : IQueryHandlerWithResult<string, GetDownloadUrlQuery>
{
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<GetDownloadUrlQuery> _validator;
    private readonly ILogger<GetDownloadUrlHandler> _logger;

    public GetDownloadUrlHandler(
        IS3Provider s3Provider,
        ILogger<GetDownloadUrlHandler> logger,
        IValidator<GetDownloadUrlQuery> validator)
    {
        _s3Provider = s3Provider;
        _logger = logger;
        _validator = validator;
    }

    public async Task<Result<string, Error>> Handle(GetDownloadUrlQuery query, CancellationToken cancellationToken)
    {
        var validatorResult = await _validator.ValidateAsync(query, cancellationToken);
        if (!validatorResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {Query}", query);
            return validatorResult.ToErrors();
        }

        string path = query.Path;

        (string bucket, string? prefix, string key) = StorageKeyParser.TryParse(path);

        var storageKey = StorageKey.Create(bucket, prefix, key).Value;

        var downloadResult = await _s3Provider.GetDownloadUrlAsync(storageKey);

        if (downloadResult.IsFailure)
        {
            _logger.LogInformation("Failed generation to download file url with id:{Key}", key);
            return downloadResult.Error.ToErrors();
        }

        _logger.LogInformation("Download file url was generated with id:{Key}", key);

        return downloadResult.Value.PresignedUrl;
    }
}
