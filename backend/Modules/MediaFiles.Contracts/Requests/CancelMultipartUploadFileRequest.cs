namespace MediaFiles.Contracts.Requests;

public record CancelMultipartUploadFileRequest(
    Guid MediaAssetId,
    string UploadId);