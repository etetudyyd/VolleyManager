namespace Tournaments.Contracts.Responses;

public sealed record TournamentDetailsResponse
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset EndsAt { get; init; }
    public DateTimeOffset RegistrationDeadline { get; init; }
    public int MaxTeams { get; init; }
    public int MaxPlayersPerTeam { get; init; }
    
    public int MaxGroupsPerTeam { get; init; }
    public string TournamentType { get; init; } = string.Empty;
    public decimal RegistrationFee { get; init; }
}

