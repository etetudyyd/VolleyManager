using MediaFiles.Contracts.Dtos;

namespace MediaFiles.Contracts.Responses;

public record StartMultipartUploadFileResponse(
    Guid MediaAssetId,
    string UploadId,
    IReadOnlyList<ChunkUploadUrl> ChunkUploadUrls,
    int ChunkSize
    );