namespace MediaFiles.Contracts.Responses;

public record GetChunkUploadUrlFileResponse(
    string UploadUrl,
    int PartNumber);