namespace Matches.Contracts.Responses;

public sealed record GetMatchesResponse(IReadOnlyCollection<MatchResponse> Items);
