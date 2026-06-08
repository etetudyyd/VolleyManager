namespace Matches.Contracts.Responses;

public sealed record MatchResponse(
    Guid Id,
    Guid TournamentId,
    Guid? HomeTournamentTeamId,
    Guid? AwayTournamentTeamId,
    DateTimeOffset? ScheduledAt,
    string? Court,
    string Stage,
    int? RoundNumber,
    int? BracketPosition,
    string? HomePlaceholder,
    string? AwayPlaceholder,
    string Status,
    int HomeSetsWon,
    int AwaySetsWon,
    Guid? WinnerTournamentTeamId,
    IReadOnlyCollection<MatchSetResponse> Sets);

public sealed record MatchSetResponse(
    Guid Id,
    Guid MatchId,
    int SetNumber,
    int HomePoints,
    int AwayPoints);
