namespace Tournaments.Contracts.Responses;

public sealed record GetTournamentsResponse(IReadOnlyCollection<TournamentListItemResponse> Items);
