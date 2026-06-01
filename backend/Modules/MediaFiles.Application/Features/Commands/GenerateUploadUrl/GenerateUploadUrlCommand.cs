namespace MediaFiles.Application.Features.Commands.GenerateUploadUrl;

public record GenerateUploadUrlCommand(Guid FileId) : ICommand;