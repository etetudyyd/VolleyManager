namespace TournamentTeams.Contracts.Responses;

public sealed record TournamentTeamResponse(
    Guid Id,
    Guid TournamentId,
    string Name,
    Guid? CaptainPlayerId,
    string Status,
    string PaymentStatus,
    int PlayersCount);
