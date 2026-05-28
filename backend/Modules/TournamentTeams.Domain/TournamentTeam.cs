using CSharpFunctionalExtensions;
using SharedKernel;

namespace TournamentTeams.Domain;

public sealed class TournamentTeam
{
    private TournamentTeam()
    {
        Name = string.Empty;
        Status = TournamentTeamStatus.Submitted;
    }

    private TournamentTeam(Guid id, Guid tournamentId, string name, Guid? captainPlayerId, DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        Name = name;
        CaptainPlayerId = captainPlayerId;
        Status = TournamentTeamStatus.Submitted;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public string Name { get; private set; }
    public Guid? CaptainPlayerId { get; private set; }
    public TournamentTeamStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<TournamentTeam, Error> Create(Guid tournamentId, string name, Guid? captainPlayerId, TimeProvider timeProvider)
    {
        if (tournamentId == Guid.Empty)
        {
            return TournamentTeamErrors.TournamentIdIsRequired;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return TournamentTeamErrors.NameIsRequired;
        }

        return new TournamentTeam(Guid.CreateVersion7(), tournamentId, name.Trim(), captainPlayerId, timeProvider.GetUtcNow());
    }
}

public enum TournamentTeamStatus
{
    Submitted,
    Approved,
    Rejected,
    Cancelled,
}

public static class TournamentTeamErrors
{
    public static Error TournamentIdIsRequired =>
        Error.Validation("tournamentTeam.tournamentId.required", "Tournament id is required.", "tournamentId");

    public static Error NameIsRequired =>
        Error.Validation("tournamentTeam.name.required", "Tournament team name is required.", "name");

    public static Error NotFound(Guid id) =>
        Error.NotFound("tournamentTeam.notFound", $"Tournament team '{id}' was not found.", "id");
}
