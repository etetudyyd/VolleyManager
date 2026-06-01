namespace MediaFiles.Application.Features.Commands.UploadAvatar;

public record UploadTournamentAvatarCommand(Guid TournamentId, IFormFile FormFile) : ICommand;
