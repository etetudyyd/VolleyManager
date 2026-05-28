namespace Matches.Contracts.Requests;

public sealed record UpdateMatchScoreRequest(IReadOnlyCollection<MatchSetRequest> Sets);

public sealed record MatchSetRequest(int SetNumber, int HomePoints, int AwayPoints);
