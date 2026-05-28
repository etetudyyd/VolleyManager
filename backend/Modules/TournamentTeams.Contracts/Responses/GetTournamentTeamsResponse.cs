namespace TournamentTeams.Contracts.Responses;

public sealed record GetTournamentTeamsResponse(IReadOnlyCollection<TournamentTeamResponse> Items);
