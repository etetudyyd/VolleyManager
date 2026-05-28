using Core.Abstractions;
using Players.Contracts.Requests;

namespace Players.Application.Features.UpdatePlayer;

public sealed record UpdatePlayerCommand(Guid Id, string FirstName, string LastName, DateOnly? BirthDate, string? Position) : ICommand;

public static class UpdatePlayerCommandMapper
{
    public static UpdatePlayerCommand FromRequest(Guid id, UpdatePlayerRequest request) =>
        new(id, request.FirstName, request.LastName, request.BirthDate, request.Position);
}
