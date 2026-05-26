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
        VOs.TournamentSlug slug,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        TournamentTimeZone timeZone,
        TournamentTeamLimit maxTeams,
        TournamentRosterLimit maxPlayersPerTeam,
        RegistrationFee registrationFee,
        Currency currency,
        DateTimeOffset createdAt)
    {
        Id = id;
        Title = title;
        Slug = slug;
        Description = description;
        StartsAt = startsAt;
        EndsAt = endsAt;
        RegistrationDeadline = registrationDeadline;
        TimeZone = timeZone;
        MaxTeams = maxTeams;
        MaxPlayersPerTeam = maxPlayersPerTeam;
        RegistrationFee = registrationFee;
        Currency = currency;
        Status = TournamentStatus.Draft;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public TournamentTitle Title { get; private set; }

    public VOs.TournamentSlug Slug { get; private set; }

    public string? Description { get; private set; }

    public TournamentStatus Status { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public DateTimeOffset RegistrationDeadline { get; private set; }

    public TournamentTimeZone TimeZone { get; private set; }

    public TournamentTeamLimit MaxTeams { get; private set; }

    public TournamentRosterLimit MaxPlayersPerTeam { get; private set; }

    public RegistrationFee RegistrationFee { get; private set; }

    public Currency Currency { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public uint Version { get; private set; }

    public static Result<Tournament, Error> Create(
        string title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        string timeZone,
        int maxTeams,
        int maxPlayersPerTeam,
        decimal registrationFee,
        string currency,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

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

        Result<TournamentTimeZone, Error> timeZoneResult = TournamentTimeZone.Create(timeZone);
        if (timeZoneResult.IsFailure)
        {
            return timeZoneResult.Error;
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

        Result<RegistrationFee, Error> registrationFeeResult = RegistrationFee.Create(registrationFee);
        if (registrationFeeResult.IsFailure)
        {
            return registrationFeeResult.Error;
        }

        Result<Currency, Error> currencyResult = Currency.Create(currency);
        if (currencyResult.IsFailure)
        {
            return currencyResult.Error;
        }

        Result<VOs.TournamentSlug, Error> slugResult = VOs.TournamentSlug.FromTitle(titleResult.Value);
        if (slugResult.IsFailure)
        {
            return slugResult.Error;
        }

        return new Tournament(
            Guid.CreateVersion7(),
            titleResult.Value,
            slugResult.Value,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            startsAt.ToUniversalTime(),
            endsAt.ToUniversalTime(),
            registrationDeadline.ToUniversalTime(),
            timeZoneResult.Value,
            maxTeamsResult.Value,
            maxPlayersPerTeamResult.Value,
            registrationFeeResult.Value,
            currencyResult.Value,
            timeProvider.GetUtcNow());
    }

    public UnitResult<Error> OpenRegistration(TimeProvider timeProvider)
    {
        Status = TournamentStatus.RegistrationOpen;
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
