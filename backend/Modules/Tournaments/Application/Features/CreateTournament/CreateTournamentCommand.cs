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
    string TimeZone,
    int MaxTeams,
    int MaxPlayersPerTeam,
    decimal RegistrationFee,
    string Currency) : ICommand;

public static class CreateTournamentCommandMapper
{
    public static CreateTournamentCommand FromRequest(CreateTournamentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new CreateTournamentCommand(
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            request.RegistrationDeadline,
            request.TimeZone,
            request.MaxTeams,
            request.MaxPlayersPerTeam,
            request.RegistrationFee,
            request.Currency);
    }
}
