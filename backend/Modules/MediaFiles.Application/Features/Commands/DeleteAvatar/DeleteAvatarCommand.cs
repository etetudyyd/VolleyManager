namespace MediaFiles.Application.Features.Commands.DeleteAvatar;

public sealed record DeleteAvatarCommand(string OwnerContext, Guid OwnerId) : ICommand;
