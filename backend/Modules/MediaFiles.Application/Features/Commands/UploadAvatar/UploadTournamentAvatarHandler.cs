using MediaFiles.Application.Features.Commands.Upload;

namespace MediaFiles.Application.Features.Commands.UploadAvatar;

public class UploadTournamentAvatarHandler : ICommandHandler<Guid, UploadTournamentAvatarCommand>
{
    private readonly UploadFileHandler _uploadFileHandler;

    public UploadTournamentAvatarHandler(UploadFileHandler uploadFileHandler)
    {
        _uploadFileHandler = uploadFileHandler;
    }

    public async Task<Result<Guid, Error>> Handle(
        UploadTournamentAvatarCommand command,
        CancellationToken cancellationToken = default)
    {
        var request = new UploadFileRequest(
            command.FormFile,
            "avatar",
            "tournament",
            command.TournamentId);

        return await _uploadFileHandler.Handle(new UploadFileCommand(request), cancellationToken);
    }
}
