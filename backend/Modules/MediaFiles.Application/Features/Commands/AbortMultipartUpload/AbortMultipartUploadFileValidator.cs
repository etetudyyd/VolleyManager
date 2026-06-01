namespace MediaFiles.Application.Features.Commands.AbortMultipartUpload;

public class AbortMultipartUploadFileValidator : AbstractValidator<AbortMultipartUploadFileCommand>
{
    public AbortMultipartUploadFileValidator()
    {
        RuleFor(f => f.Request.MediaAssetId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("MediaAssetId"));

        RuleFor(f => f.Request.UploadId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("UploadId"));
    }
}