namespace Matches.Contracts.Requests;

public sealed record GenerateMatchesRequest(
    Guid TournamentId,
    DateTimeOffset StartAt,
    int GroupsCount,
    int? MatchDurationMinutes,
    string? Court);
