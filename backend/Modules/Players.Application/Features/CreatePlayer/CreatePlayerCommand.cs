using Core.Abstractions;
using Players.Contracts.Requests;

namespace Players.Application.Features.CreatePlayer;

public sealed record CreatePlayerCommand(Guid? UserId, string FirstName, string LastName, DateOnly? BirthDate, string? Position) : ICommand;

public static class CreatePlayerCommandMapper
{
    public static CreatePlayerCommand FromRequest(CreatePlayerRequest request) =>
        new(request.UserId, request.FirstName, request.LastName, request.BirthDate, request.Position);
}
