namespace Matches.Contracts.Requests;

public sealed record CreateMatchRequest(Guid TournamentId, Guid HomeTournamentTeamId, Guid AwayTournamentTeamId, DateTimeOffset? ScheduledAt, string? Court);
