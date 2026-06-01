namespace MediaFiles.Contracts.Requests;

public record AbortMultipartUploadFileRequest(
    Guid MediaAssetId,
    string UploadId);