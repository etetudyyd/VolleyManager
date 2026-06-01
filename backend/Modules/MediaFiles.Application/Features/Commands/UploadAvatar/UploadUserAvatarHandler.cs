using MediaFiles.Application.Features.Commands.Upload;

namespace MediaFiles.Application.Features.Commands.UploadAvatar;

public class UploadUserAvatarHandler : ICommandHandler<Guid, UploadUserAvatarCommand>
{
    private readonly UploadFileHandler _uploadFileHandler;

    public UploadUserAvatarHandler(UploadFileHandler uploadFileHandler)
    {
        _uploadFileHandler = uploadFileHandler;
    }

    public async Task<Result<Guid, Error>> Handle(
        UploadUserAvatarCommand command,
        CancellationToken cancellationToken = default)
    {
        var request = new UploadFileRequest(
            command.FormFile,
            "avatar",
            "user",
            command.UserId);

        return await _uploadFileHandler.Handle(new UploadFileCommand(request), cancellationToken);
    }
}
