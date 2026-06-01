namespace MediaFiles.Application.Models;

public record MediaUrl(StorageKey StorageKey, string PresignedUrl);