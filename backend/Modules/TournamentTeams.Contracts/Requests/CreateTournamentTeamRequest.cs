namespace TournamentTeams.Contracts.Requests;

public sealed record CreateTournamentTeamRequest(Guid TournamentId, string Name, Guid? CaptainPlayerId);
