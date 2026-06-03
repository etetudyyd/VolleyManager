using CSharpFunctionalExtensions;
using SharedKernel;

namespace TournamentTeams.Domain;

public sealed class TournamentTeam
{
    private TournamentTeam()
    {
        Name = string.Empty;
        Status = TournamentTeamStatus.Submitted;
        PaymentStatus = TournamentTeamPaymentStatus.Unpaid;
    }

    private TournamentTeam(Guid id, Guid tournamentId, string name, Guid? captainPlayerId, DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        Name = name;
        CaptainPlayerId = captainPlayerId;
        Status = TournamentTeamStatus.Submitted;
        PaymentStatus = TournamentTeamPaymentStatus.Unpaid;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public string Name { get; private set; }
    public Guid? CaptainPlayerId { get; private set; }
    public TournamentTeamStatus Status { get; private set; }
    public TournamentTeamPaymentStatus PaymentStatus { get; private set; }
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

    public UnitResult<Error> Rename(string name, TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return TournamentTeamErrors.NameIsRequired;
        }

        Name = name.Trim();
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> SetPaymentStatus(string paymentStatus, TimeProvider timeProvider)
    {
        if (!Enum.TryParse(paymentStatus.Trim(), ignoreCase: true, out TournamentTeamPaymentStatus parsed))
        {
            return TournamentTeamErrors.PaymentStatusIsInvalid;
        }

        PaymentStatus = parsed;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }
}

public enum TournamentTeamStatus
{
    Submitted,
    Approved,
    Rejected,
    Cancelled,
}

public enum TournamentTeamPaymentStatus
{
    Unpaid,
    Pending,
    Paid,
}

public static class TournamentTeamErrors
{
    public static Error TournamentIdIsRequired =>
        Error.Validation("tournamentTeam.tournamentId.required", "Tournament id is required.", "tournamentId");

    public static Error NameIsRequired =>
        Error.Validation("tournamentTeam.name.required", "Tournament team name is required.", "name");

    public static Error PaymentStatusIsInvalid =>
        Error.Validation("tournamentTeam.paymentStatus.invalid", "Tournament team payment status is invalid.", "paymentStatus");

    public static Error NotFound(Guid id) =>
        Error.NotFound("tournamentTeam.notFound", $"Tournament team '{id}' was not found.", "id");

    public static Error RegistrationDeadlinePassed =>
        Error.Authorization("tournamentTeam.registrationDeadline.passed", "Registration deadline has passed.");

    public static Error Forbidden =>
        Error.Authorization("tournamentTeam.forbidden", "You do not have permission to manage this team.");

    public static Error PlayerAlreadyInTournamentTeam =>
        Error.Conflict("tournamentTeam.player.alreadyInTeam", "Player is already in a team for this tournament.");

    public static Error PlayerGenderIsRequired =>
        Error.Validation("tournamentTeam.player.gender.required", "Player gender must be filled before joining a tournament team.", "gender");

    public static Error WomenTournamentRequiresFemale =>
        Error.Validation("tournamentTeam.player.gender.womenOnly", "This tournament accepts only female players.", "gender");

    public static Error MixedTournamentRequiresFemale =>
        Error.Validation("tournamentTeam.player.gender.mixedRequiresFemale", "Mixed tournament team must include at least one female player.", "gender");

    public static Error PlayerPositionIsInvalid =>
        Error.Validation("tournamentTeam.player.position.invalid", "Tournament player position is invalid.", "position");
}
