namespace MediaFiles.Application.Features.Commands.Delete;

public record DeleteFileCommand(Guid FileId) : ICommand;