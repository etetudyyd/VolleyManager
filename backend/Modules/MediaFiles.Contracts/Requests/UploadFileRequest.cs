using Microsoft.AspNetCore.Http;

namespace MediaFiles.Contracts.Requests;

public record UploadFileRequest(IFormFile FormFile, string AssetType, string Context, Guid ContextId);