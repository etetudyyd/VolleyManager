namespace TournamentTeams.Contracts.Responses;

public sealed record TournamentTeamPlayerResponse(Guid Id, Guid TournamentId, Guid TournamentTeamId, Guid PlayerId, bool IsCaptain, string? TournamentPosition);
