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

    private Match(Guid id, Guid tournamentId, Guid homeTournamentTeamId, Guid awayTournamentTeamId, DateTimeOffset? scheduledAt, string? court, DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        HomeTournamentTeamId = homeTournamentTeamId;
        AwayTournamentTeamId = awayTournamentTeamId;
        ScheduledAt = scheduledAt;
        Court = string.IsNullOrWhiteSpace(court) ? null : court.Trim();
        Status = MatchStatus.Scheduled;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid HomeTournamentTeamId { get; private set; }
    public Guid AwayTournamentTeamId { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public string? Court { get; private set; }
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

        return new Match(Guid.CreateVersion7(), tournamentId, homeTournamentTeamId, awayTournamentTeamId, scheduledAt?.ToUniversalTime(), court, timeProvider.GetUtcNow());
    }

    public UnitResult<Error> ConfirmScore(IEnumerable<(int SetNumber, int HomePoints, int AwayPoints)> sets, TimeProvider timeProvider)
    {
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

    public static Error NotFound(Guid id) =>
        Error.NotFound("match.notFound", $"Match '{id}' was not found.", "id");
}
