using MediaFiles.Contracts.Dtos;

namespace MediaFiles.Contracts.Requests;

public record CompleteMultipartUploadFileRequest(
    Guid MediaAssetId,
    string UploadId,
    IReadOnlyList<PartETagDto> PartETags);