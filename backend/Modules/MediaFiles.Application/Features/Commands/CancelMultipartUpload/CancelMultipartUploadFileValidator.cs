namespace MediaFiles.Application.Features.Commands.CancelMultipartUpload;

public class CancelMultipartUploadFileValidator : AbstractValidator<CancelMultipartUploadFileCommand>
{
    public CancelMultipartUploadFileValidator()
    {
        RuleFor(f => f.Request.MediaAssetId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("MediaAssetId"));

        RuleFor(f => f.Request.UploadId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("UploadId"));
    }
}