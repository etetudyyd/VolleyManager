namespace TournamentTeams.Contracts.Requests;

public sealed record AddTournamentTeamPlayerRequest(Guid PlayerId, bool IsCaptain);
