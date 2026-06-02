using CSharpFunctionalExtensions;
using SharedKernel;

namespace TournamentTeams.Domain;

public sealed class TournamentTeamJoinRequest
{
    private TournamentTeamJoinRequest()
    {
    }

    private TournamentTeamJoinRequest(
        Guid id,
        Guid tournamentId,
        Guid tournamentTeamId,
        Guid playerId,
        DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        TournamentTeamId = tournamentTeamId;
        PlayerId = playerId;
        Status = TournamentTeamJoinRequestStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid TournamentTeamId { get; private set; }
    public Guid PlayerId { get; private set; }
    public TournamentTeamJoinRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<TournamentTeamJoinRequest, Error> Create(
        Guid tournamentId,
        Guid tournamentTeamId,
        Guid playerId,
        TimeProvider timeProvider)
    {
        if (tournamentId == Guid.Empty || tournamentTeamId == Guid.Empty || playerId == Guid.Empty)
        {
            return Error.Validation("tournamentTeamJoinRequest.invalid", "Join request data is invalid.");
        }

        return new TournamentTeamJoinRequest(
            Guid.CreateVersion7(),
            tournamentId,
            tournamentTeamId,
            playerId,
            timeProvider.GetUtcNow());
    }

    public UnitResult<Error> Approve(TimeProvider timeProvider)
    {
        if (Status is not TournamentTeamJoinRequestStatus.Pending)
        {
            return TournamentTeamJoinRequestErrors.AlreadyProcessed;
        }

        Status = TournamentTeamJoinRequestStatus.Approved;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> Reject(TimeProvider timeProvider)
    {
        if (Status is not TournamentTeamJoinRequestStatus.Pending)
        {
            return TournamentTeamJoinRequestErrors.AlreadyProcessed;
        }

        Status = TournamentTeamJoinRequestStatus.Rejected;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }
}

public enum TournamentTeamJoinRequestStatus
{
    Pending,
    Approved,
    Rejected,
}

public static class TournamentTeamJoinRequestErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("tournamentTeamJoinRequest.notFound", $"Join request '{id}' was not found.", "id");

    public static Error AlreadyPending =>
        Error.Conflict("tournamentTeamJoinRequest.alreadyPending", "Player already has a pending join request for this team.");

    public static Error AlreadyProcessed =>
        Error.Conflict("tournamentTeamJoinRequest.alreadyProcessed", "Join request has already been processed.");
}
