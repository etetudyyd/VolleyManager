namespace Players.Contracts.Responses;

public sealed record GetPlayersResponse(IReadOnlyCollection<PlayerResponse> Items);
