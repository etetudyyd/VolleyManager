using System.Text.Json.Serialization;

namespace Tournaments.Contracts.Requests;

public sealed record CreateTournamentRequest(
    [property: JsonRequired]
    string Title,
    string? Description,
    [property: JsonRequired]
    DateTimeOffset StartsAt,
    [property: JsonRequired]
    DateTimeOffset EndsAt,
    [property: JsonRequired]
    DateTimeOffset RegistrationDeadline,
    [property: JsonRequired]
    string TimeZone,
    [property: JsonRequired]
    int MaxTeams,
    [property: JsonRequired]
    int MaxPlayersPerTeam,
    [property: JsonRequired]
    decimal RegistrationFee,
    [property: JsonRequired]
    string Currency);
