namespace MediaFiles.Application.Features.Commands.Upload;

public class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    public UploadFileCommandValidator()
    {
        RuleFor(f => f.Request)
            .NotNull()
            .WithError(GeneralErrors.ValueIsInvalid());

        RuleFor(f => f.Request)
            .MustBeValueObject(r => MediaOwner.Create(r.Context, r.ContextId));

        RuleFor(f => f.Request.FormFile)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired(nameof(UploadFileRequest.FormFile)));

        RuleFor(f => f.Request.FormFile.ContentType).MustBeValueObject(ContentType.Create);

        RuleFor(f => f.Request.FormFile.Length).GreaterThan(0)
            .WithError(GeneralErrors.ValueIsInvalid(nameof(UploadFileRequest.FormFile)));

        RuleFor(f => f.Request.AssetType)
            .Must(type => Enum.TryParse<AssetType>(type, true, out _))
            .WithError(GeneralErrors.ValueIsInvalid());
    }
}