namespace Matches.Contracts.Requests;

public sealed record CreateMatchRequest(Guid TournamentId, Guid HomeTournamentTeamId, Guid AwayTournamentTeamId, DateTimeOffset? ScheduledAt, string? Court);

public sealed record UpdateMatchRequest(Guid? HomeTournamentTeamId, Guid? AwayTournamentTeamId, DateTimeOffset? ScheduledAt, string? Court);

public sealed record UpdateMatchStatusRequest(string Status);

public sealed record RotateGamesRequest(Guid FirstMatchId, Guid SecondMatchId);
