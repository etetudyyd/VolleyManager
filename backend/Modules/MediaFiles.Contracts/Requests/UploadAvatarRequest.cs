using Microsoft.AspNetCore.Http;

namespace MediaFiles.Contracts.Requests;

public record UploadAvatarRequest(IFormFile FormFile);
