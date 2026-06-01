namespace MediaFiles.Application.Features.Commands.Upload;

public record UploadFileCommand(UploadFileRequest Request) : ICommand;