using Core.Abstractions;
using Tournaments.Contracts;
using Tournaments.Contracts.Requests;

namespace Tournaments.Application.Features.CreateTournament;

public sealed record CreateTournamentCommand(
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset RegistrationDeadline,
    int MaxTeams,
    int MaxPlayersPerTeam,
    int MaxGroupsPerTeam,
    string TournamentType,
    decimal RegistrationFee) : ICommand;

public static class CreateTournamentCommandMapper
{
    public static CreateTournamentCommand FromRequest(CreateTournamentRequest request)
    {
        return new CreateTournamentCommand(
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            request.RegistrationDeadline,
            request.MaxTeams,
            request.MaxPlayersPerTeam,
            request.MaxGroupsPerTeam,
            request.TournamentType,
            request.RegistrationFee);
    }
}
