using MediaFiles.Application.FilesStorage;

namespace MediaFiles.Application.Features.Queries.GetDownloadUrl;

public class GetDownloadUrlQueryValidator : AbstractValidator<GetDownloadUrlQuery>
{
    public GetDownloadUrlQueryValidator()
    {
        RuleFor(x => x.Path)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired("Path is required"))
            .Must(StorageKeyParser.BeValidPathStructure)
            .WithError(GeneralErrors.ValueIsInvalid("Path must have at least 2 parts separated by slashes"))
            .MustBeValueObject(p =>
            {
                (string location, string? prefix, string key) = StorageKeyParser.TryParse(p);
                return StorageKey.Create(location, prefix, key);
            });
    }
}