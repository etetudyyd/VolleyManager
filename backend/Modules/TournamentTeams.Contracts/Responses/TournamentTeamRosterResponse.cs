namespace TournamentTeams.Contracts.Responses;

public sealed record TournamentTeamRosterResponse(
    Guid TeamId,
    Guid TournamentId,
    string TeamName,
    Guid? CaptainPlayerId,
    string Status,
    string PaymentStatus,
    bool MissingFemalePlayer,
    IReadOnlyList<TournamentTeamRosterPlayerResponse> Players);

public sealed record TournamentTeamRosterPlayerResponse(
    Guid PlayerId,
    string FirstName,
    string LastName,
    bool IsCaptain,
    string? TournamentPosition);
