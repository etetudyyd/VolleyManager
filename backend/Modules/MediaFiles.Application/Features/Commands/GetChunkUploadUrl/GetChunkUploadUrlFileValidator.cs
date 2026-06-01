namespace MediaFiles.Application.Features.Commands.GetChunkUploadUrl;

public class GetChunkUploadUrlFileValidator : AbstractValidator<GetChunkUploadUrlFileCommand>
{
    public GetChunkUploadUrlFileValidator()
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

        RuleFor(f => f.Request.PartNumber)
            .NotNull()
            .WithError(GeneralErrors.ValueIsRequired("PartNumber"))
            .GreaterThan(0)
            .WithError(GeneralErrors.ValueIsInvalid("PartNumber must be greater than 0."));
    }
}