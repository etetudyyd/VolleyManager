namespace Tournaments.Contracts.Responses;

public sealed record TournamentListItemResponse(
    Guid Id,
    string Slug,
    string Title,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int MaxTeams);
