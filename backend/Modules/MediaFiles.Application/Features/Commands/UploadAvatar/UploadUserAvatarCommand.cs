namespace MediaFiles.Application.Features.Commands.UploadAvatar;

public record UploadUserAvatarCommand(Guid UserId, IFormFile FormFile) : ICommand;
