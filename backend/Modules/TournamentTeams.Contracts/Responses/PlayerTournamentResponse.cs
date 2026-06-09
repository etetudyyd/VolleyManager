namespace TournamentTeams.Contracts.Responses;

public sealed record PlayerTournamentResponse(
    Guid TournamentId,
    string Slug,
    string Title,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    Guid TeamId,
    string TeamName,
    int CompletedMatchesCount);
