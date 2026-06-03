namespace TournamentTeams.Contracts.Responses;

public sealed record TeamNotificationResponse(
    Guid Id,
    string Type,
    Guid TournamentId,
    Guid TournamentTeamId,
    string TeamName,
    Guid PlayerId,
    string PlayerFirstName,
    string PlayerLastName,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
