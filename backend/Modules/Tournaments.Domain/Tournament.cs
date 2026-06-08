using CSharpFunctionalExtensions;
using SharedKernel;
using Tournaments.Domain.VOs;

namespace Tournaments.Domain;

public sealed class Tournament
{
    private Tournament()
    {
    }

    private Tournament(
        Guid id,
        TournamentTitle title,
        TournamentSlug slug,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        TournamentTeamLimit amountOfTeamsValid,
        TournamentRosterLimit playersPerTeamValid,
        TournamentGroupsLimit groupsPerTeamValid,
        TournamentType tournamentType,
        RegistrationFee registrationFee,
        DateTimeOffset createdAt)
    {
        Id = id;
        Title = title;
        Slug = slug;
        Description = description;
        StartsAt = startsAt;
        EndsAt = endsAt;
        RegistrationDeadline = registrationDeadline;
        AmountOfTeamsValid = amountOfTeamsValid;
        PlayersPerTeamValid = playersPerTeamValid;
        GroupsPerTeamValid = groupsPerTeamValid;
        TournamentType = tournamentType;
        RegistrationFee = registrationFee;
        Status = TournamentStatus.Draft;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public TournamentTitle Title { get; private set; }

    public TournamentSlug Slug { get; private set; }

    public string? Description { get; private set; }

    public TournamentStatus Status { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public DateTimeOffset RegistrationDeadline { get; private set; }

    public TournamentTeamLimit AmountOfTeamsValid { get; private set; }

    public TournamentRosterLimit PlayersPerTeamValid { get; private set; }
    
    public TournamentGroupsLimit GroupsPerTeamValid { get; private set; }
    
    public TournamentType TournamentType { get; private set; }

    public RegistrationFee RegistrationFee { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public uint Version { get; private set; }

    public static Result<Tournament, Error> Create(
        string title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        int maxTeams,
        int maxPlayersPerTeam,
        int maxGroupsPerTeam,
        string tournamentType,
        decimal registrationFee,
        TimeProvider timeProvider)
    {
        Result<TournamentTitle, Error> titleResult = TournamentTitle.Create(title);
        if (titleResult.IsFailure)
        {
            return titleResult.Error;
        }

        if (startsAt >= endsAt)
        {
            return TournamentErrors.DatesAreInvalid;
        }

        if (registrationDeadline >= startsAt)
        {
            return TournamentErrors.RegistrationDeadlineIsInvalid;
        }

        Result<TournamentTeamLimit, Error> maxTeamsResult = TournamentTeamLimit.Create(maxTeams);
        if (maxTeamsResult.IsFailure)
        {
            return maxTeamsResult.Error;
        }

        Result<TournamentRosterLimit, Error> maxPlayersPerTeamResult = TournamentRosterLimit.Create(maxPlayersPerTeam);
        if (maxPlayersPerTeamResult.IsFailure)
        {
            return maxPlayersPerTeamResult.Error;
        }
        
        Result<TournamentGroupsLimit, Error> groupsPerTeamValidResult = TournamentGroupsLimit.Create(maxGroupsPerTeam);
        if (groupsPerTeamValidResult.IsFailure)
        {
            return groupsPerTeamValidResult.Error;
        }

        Result<TournamentType, Error> tournamentTypeResult = TournamentType.Create(tournamentType);
        if (tournamentTypeResult.IsFailure)
        {
            return tournamentTypeResult.Error;
        }

        Result<RegistrationFee, Error> registrationFeeResult = RegistrationFee.Create(registrationFee);
        if (registrationFeeResult.IsFailure)
        {
            return registrationFeeResult.Error;
        }

        TournamentSlug slug = TournamentSlug.FromTournamentDate(startsAt);

        return new Tournament(
            Guid.CreateVersion7(),
            titleResult.Value,
            slug,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            startsAt.ToUniversalTime(),
            endsAt.ToUniversalTime(),
            registrationDeadline.ToUniversalTime(),
            maxTeamsResult.Value,
            maxPlayersPerTeamResult.Value,
            groupsPerTeamValidResult.Value,
            tournamentTypeResult.Value,
            registrationFeeResult.Value,
            timeProvider.GetUtcNow());
    }

    public UnitResult<Error> OpenRegistration(TimeProvider timeProvider)
    {
        Status = TournamentStatus.RegistrationOpen;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> SetStatus(TournamentStatus status, TimeProvider timeProvider)
    {
        Status = status;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public bool ApplyDateStatus(DateTimeOffset now, TimeProvider timeProvider)
    {
        if (Status is TournamentStatus.Archived)
        {
            return false;
        }

        TournamentStatus nextStatus = Status;

        if (now >= EndsAt)
        {
            nextStatus = TournamentStatus.Completed;
        }
        else if (now >= StartsAt)
        {
            nextStatus = TournamentStatus.InProgress;
        }
        else if (now >= RegistrationDeadline && Status is TournamentStatus.RegistrationOpen)
        {
            nextStatus = TournamentStatus.RegistrationClosed;
        }

        if (nextStatus == Status)
        {
            return false;
        }

        Status = nextStatus;
        UpdatedAt = timeProvider.GetUtcNow();

        return true;
    }

    public UnitResult<Error> UpdateDetails(
        string title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        int maxTeams,
        int maxPlayersPerTeam,
        int maxGroupsPerTeam,
        string tournamentType,
        decimal registrationFee,
        TimeProvider timeProvider)
    {
        Result<TournamentTitle, Error> titleResult = TournamentTitle.Create(title);
        if (titleResult.IsFailure)
        {
            return titleResult.Error;
        }

        if (startsAt >= endsAt)
        {
            return TournamentErrors.DatesAreInvalid;
        }

        if (registrationDeadline >= startsAt)
        {
            return TournamentErrors.RegistrationDeadlineIsInvalid;
        }

        Result<TournamentTeamLimit, Error> maxTeamsResult = TournamentTeamLimit.Create(maxTeams);
        if (maxTeamsResult.IsFailure)
        {
            return maxTeamsResult.Error;
        }

        Result<TournamentRosterLimit, Error> maxPlayersPerTeamResult = TournamentRosterLimit.Create(maxPlayersPerTeam);
        if (maxPlayersPerTeamResult.IsFailure)
        {
            return maxPlayersPerTeamResult.Error;
        }

        Result<TournamentGroupsLimit, Error> maxGroupsPerTeamResult = TournamentGroupsLimit.Create(maxGroupsPerTeam);
        if (maxGroupsPerTeamResult.IsFailure)
        {
            return maxGroupsPerTeamResult.Error;
        }

        Result<TournamentType, Error> tournamentTypeResult = TournamentType.Create(tournamentType);
        if (tournamentTypeResult.IsFailure)
        {
            return tournamentTypeResult.Error;
        }

        Result<RegistrationFee, Error> registrationFeeResult = RegistrationFee.Create(registrationFee);
        if (registrationFeeResult.IsFailure)
        {
            return registrationFeeResult.Error;
        }

        Title = titleResult.Value;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        StartsAt = startsAt.ToUniversalTime();
        EndsAt = endsAt.ToUniversalTime();
        RegistrationDeadline = registrationDeadline.ToUniversalTime();
        AmountOfTeamsValid = maxTeamsResult.Value;
        PlayersPerTeamValid = maxPlayersPerTeamResult.Value;
        GroupsPerTeamValid = maxGroupsPerTeamResult.Value;
        TournamentType = tournamentTypeResult.Value;
        RegistrationFee = registrationFeeResult.Value;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }
}

public enum TournamentStatus
{
    Draft = 0,
    RegistrationOpen = 1,
    RegistrationClosed = 2,
    InProgress = 3,
    Completed = 4,
    Archived = 5,
}

public static class TournamentErrors
{
    public static Error TitleIsRequired =>
        Error.Validation("tournament.title.required", "Tournament title is required.", "title");

    public static Error DatesAreInvalid =>
        Error.Validation("tournament.dates.invalid", "Tournament start date must be earlier than end date.");

    public static Error RegistrationDeadlineIsInvalid =>
        Error.Validation("tournament.registrationDeadline.invalid", "Registration deadline must be earlier than tournament start date.", "registrationDeadline");

    public static Error TeamLimitsAreInvalid =>
        Error.Validation("tournament.teamLimits.invalid", "Tournament team and roster limits must be positive.");

    public static Error TournamentTypeIsInvalid =>
        Error.Validation("tournament.tournamentType.invalid", "Tournament type is invalid.");

    public static Error RegistrationFeeIsInvalid =>
        Error.Validation("tournament.registrationFee.invalid", "Registration fee is invalid.");

    public static Error NotFound(string slug) =>
        Error.NotFound("tournament.notFound", $"Tournament with slug '{slug}' was not found.", "slug");

    public static Error SlugConflict(string slug) =>
        Error.Conflict("tournament.slug.conflict", $"Tournament slug '{slug}' is already used.", "slug");
}

