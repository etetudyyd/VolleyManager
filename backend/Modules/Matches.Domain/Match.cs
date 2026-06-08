using CSharpFunctionalExtensions;
using SharedKernel;

namespace Matches.Domain;

public sealed class Match
{
    private readonly List<MatchSet> _sets = [];

    private Match()
    {
        Status = MatchStatus.Scheduled;
    }

    private Match(
        Guid id,
        Guid tournamentId,
        Guid? homeTournamentTeamId,
        Guid? awayTournamentTeamId,
        DateTimeOffset? scheduledAt,
        string? court,
        MatchStage stage,
        int? roundNumber,
        int? bracketPosition,
        string? homePlaceholder,
        string? awayPlaceholder,
        DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        HomeTournamentTeamId = homeTournamentTeamId;
        AwayTournamentTeamId = awayTournamentTeamId;
        ScheduledAt = scheduledAt;
        Court = string.IsNullOrWhiteSpace(court) ? null : court.Trim();
        Stage = stage;
        RoundNumber = roundNumber;
        BracketPosition = bracketPosition;
        HomePlaceholder = string.IsNullOrWhiteSpace(homePlaceholder) ? null : homePlaceholder.Trim();
        AwayPlaceholder = string.IsNullOrWhiteSpace(awayPlaceholder) ? null : awayPlaceholder.Trim();
        Status = MatchStatus.Scheduled;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid? HomeTournamentTeamId { get; private set; }
    public Guid? AwayTournamentTeamId { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public string? Court { get; private set; }
    public MatchStage Stage { get; private set; }
    public int? RoundNumber { get; private set; }
    public int? BracketPosition { get; private set; }
    public string? HomePlaceholder { get; private set; }
    public string? AwayPlaceholder { get; private set; }
    public MatchStatus Status { get; private set; }
    public int HomeSetsWon { get; private set; }
    public int AwaySetsWon { get; private set; }
    public Guid? WinnerTournamentTeamId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<MatchSet> Sets => _sets;

    public static Result<Match, Error> Create(Guid tournamentId, Guid homeTournamentTeamId, Guid awayTournamentTeamId, DateTimeOffset? scheduledAt, string? court, TimeProvider timeProvider)
    {
        if (tournamentId == Guid.Empty || homeTournamentTeamId == Guid.Empty || awayTournamentTeamId == Guid.Empty)
        {
            return MatchErrors.MatchDataIsInvalid;
        }

        if (homeTournamentTeamId == awayTournamentTeamId)
        {
            return MatchErrors.TeamsMustBeDifferent;
        }

        return new Match(
            Guid.CreateVersion7(),
            tournamentId,
            homeTournamentTeamId,
            awayTournamentTeamId,
            scheduledAt?.ToUniversalTime(),
            court,
            MatchStage.Group,
            null,
            null,
            null,
            null,
            timeProvider.GetUtcNow());
    }

    public static Result<Match, Error> CreateTemplate(
        Guid tournamentId,
        MatchStage stage,
        int roundNumber,
        int bracketPosition,
        DateTimeOffset? scheduledAt,
        string? court,
        string homePlaceholder,
        string awayPlaceholder,
        TimeProvider timeProvider)
    {
        if (tournamentId == Guid.Empty || roundNumber <= 0 || bracketPosition <= 0)
        {
            return MatchErrors.MatchDataIsInvalid;
        }

        if (stage is MatchStage.Group)
        {
            return MatchErrors.StageIsInvalid;
        }

        if (string.IsNullOrWhiteSpace(homePlaceholder) || string.IsNullOrWhiteSpace(awayPlaceholder))
        {
            return MatchErrors.PlaceholdersAreInvalid;
        }

        return new Match(
            Guid.CreateVersion7(),
            tournamentId,
            null,
            null,
            scheduledAt?.ToUniversalTime(),
            court,
            stage,
            roundNumber,
            bracketPosition,
            homePlaceholder,
            awayPlaceholder,
            timeProvider.GetUtcNow());
    }

    public UnitResult<Error> ConfirmScore(IEnumerable<(int SetNumber, int HomePoints, int AwayPoints)> sets, TimeProvider timeProvider)
    {
        if (HomeTournamentTeamId is null || AwayTournamentTeamId is null)
        {
            return MatchErrors.TemplateTeamsAreRequired;
        }

        MatchSet[] setItems = sets
            .OrderBy(set => set.SetNumber)
            .Select(set => MatchSet.Create(Id, set.SetNumber, set.HomePoints, set.AwayPoints))
            .ToArray();

        if (setItems.Length == 0)
        {
            return MatchErrors.ScoreIsInvalid;
        }

        _sets.Clear();
        _sets.AddRange(setItems);
        HomeSetsWon = setItems.Count(set => set.HomePoints > set.AwayPoints);
        AwaySetsWon = setItems.Count(set => set.AwayPoints > set.HomePoints);
        WinnerTournamentTeamId = HomeSetsWon == AwaySetsWon ? null : HomeSetsWon > AwaySetsWon ? HomeTournamentTeamId : AwayTournamentTeamId;
        Status = MatchStatus.Completed;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> SetTeams(Guid? homeTournamentTeamId, Guid? awayTournamentTeamId, TimeProvider timeProvider)
    {
        if (homeTournamentTeamId == Guid.Empty || awayTournamentTeamId == Guid.Empty)
        {
            return MatchErrors.MatchDataIsInvalid;
        }

        if (homeTournamentTeamId is not null && awayTournamentTeamId is not null && homeTournamentTeamId == awayTournamentTeamId)
        {
            return MatchErrors.TeamsMustBeDifferent;
        }

        HomeTournamentTeamId = homeTournamentTeamId;
        AwayTournamentTeamId = awayTournamentTeamId;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public void SwapScheduleWith(Match other, TimeProvider timeProvider)
    {
        DateTimeOffset? scheduledAt = ScheduledAt;
        string? court = Court;

        ScheduledAt = other.ScheduledAt;
        Court = other.Court;
        UpdatedAt = timeProvider.GetUtcNow();

        other.ScheduledAt = scheduledAt;
        other.Court = court;
        other.UpdatedAt = timeProvider.GetUtcNow();
    }

    public void SetSchedule(DateTimeOffset? scheduledAt, string? court, TimeProvider timeProvider)
    {
        ScheduledAt = scheduledAt?.ToUniversalTime();
        Court = string.IsNullOrWhiteSpace(court) ? null : court.Trim();
        UpdatedAt = timeProvider.GetUtcNow();
    }

    public UnitResult<Error> SetStatus(MatchStatus status, TimeProvider timeProvider)
    {
        if (Status is MatchStatus.Completed && status is not MatchStatus.Completed)
        {
            return MatchErrors.CompletedStatusIsFinal;
        }

        Status = status;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    public bool ApplyDateStatus(DateTimeOffset now, TimeProvider timeProvider)
    {
        if (Status is not MatchStatus.Scheduled || ScheduledAt is null || ScheduledAt > now)
        {
            return false;
        }

        Status = MatchStatus.InProgress;
        UpdatedAt = timeProvider.GetUtcNow();

        return true;
    }
}

public enum MatchStage
{
    Group,
    RoundOf16,
    QuarterFinal,
    SemiFinal,
    Final,
    ThirdPlace,
}

public enum MatchStatus
{
    Scheduled,
    InProgress,
    Completed,
    Postponed,
    Cancelled,
}

public static class MatchErrors
{
    public static Error MatchDataIsInvalid =>
        Error.Validation("match.data.invalid", "Match data is invalid.");

    public static Error TeamsMustBeDifferent =>
        Error.Validation("match.teams.same", "Match teams must be different.");

    public static Error ScoreIsInvalid =>
        Error.Validation("match.score.invalid", "Match score is invalid.");

    public static Error StageIsInvalid =>
        Error.Validation("match.stage.invalid", "Match stage is invalid.", "stage");

    public static Error PlaceholdersAreInvalid =>
        Error.Validation("match.placeholders.invalid", "Match placeholders are invalid.");

    public static Error TemplateTeamsAreRequired =>
        Error.Validation("match.template.teams.required", "Set both teams before confirming match score.");

    public static Error CompletedStatusIsFinal =>
        Error.Conflict("match.status.completedFinal", "Completed match status cannot be changed manually.");

    public static Error NotFound(Guid id) =>
        Error.NotFound("match.notFound", $"Match '{id}' was not found.", "id");
}
