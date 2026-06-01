namespace MediaFiles.Application.Features.Commands.CompleteMultipartUpload;

public class CompleteMultipartUploadFileValidator : AbstractValidator<CompleteMultipartUploadFileCommand>
{
    public CompleteMultipartUploadFileValidator()
    {
        RuleFor(f => f.Request)
            .NotNull()
            .WithError(GeneralErrors.ValueIsInvalid());

        RuleFor(f => f.Request.MediaAssetId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("MediaAssetId"));

        RuleFor(f => f.Request.UploadId)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("UploadId"));

        RuleForEach(f => f.Request.PartETags)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("PartETags"));
    }
}