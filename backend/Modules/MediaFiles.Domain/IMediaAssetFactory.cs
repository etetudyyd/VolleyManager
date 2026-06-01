using CSharpFunctionalExtensions;
using MediaFiles.Domain.Assets;
using MediaFiles.Domain.VOs;
using SharedKernel;

namespace MediaFiles.Domain;

public interface IMediaAssetFactory
{
    Result<VideoAsset, Error> CreateVideoForUpload(MediaData mediaData, MediaOwner owner);

    Result<PreviewAsset, Error> CreatePreviewForUpload(MediaData mediaData, MediaOwner owner);
}
