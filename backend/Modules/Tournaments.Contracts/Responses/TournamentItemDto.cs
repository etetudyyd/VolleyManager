namespace Tournaments.Contracts.Responses;

public sealed record TournamentItemDto(
    Guid Id,
    string Name,
    DateTimeOffset StartsAt);
