namespace TournamentTeams.Contracts.Responses;

public sealed record TournamentTeamJoinRequestResponse(
    Guid Id,
    Guid TournamentId,
    Guid TournamentTeamId,
    Guid PlayerId,
    string Status,
    DateTimeOffset CreatedAt);
