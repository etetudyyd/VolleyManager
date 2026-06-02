namespace MediaFiles.Application.Features.Queries.GetCurrentAvatar;

public sealed record GetCurrentAvatarQuery(string OwnerContext, Guid OwnerId) : IQuery;
