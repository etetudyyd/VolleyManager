using Core.Abstractions;
using Core.Database;
using Core.Validation;
using CSharpFunctionalExtensions;
using FluentValidation;
using Matches.Application.Abstractions;
using Matches.Contracts;
using Matches.Contracts.Requests;
using Matches.Contracts.Responses;
using Matches.Domain;
using Microsoft.Extensions.Logging;
using SharedKernel;
using TournamentTeams.Contracts;

namespace Matches.Application.Features.GenerateMatches;

public sealed record GenerateMatchesCommand(
    Guid TournamentId,
    DateTimeOffset StartAt,
    int GroupsCount,
    int? MatchDurationMinutes,
    string? Court,
    bool IncludePlayoffTemplates,
    int? PlayoffTeamsCount) : ICommand;

public static class GenerateMatchesCommandMapper
{
    public static GenerateMatchesCommand FromRequest(GenerateMatchesRequest request)
    {
        return new GenerateMatchesCommand(
            request.TournamentId,
            request.StartAt,
            request.GroupsCount,
            request.MatchDurationMinutes,
            request.Court,
            request.IncludePlayoffTemplates,
            request.PlayoffTeamsCount);
    }
}

public sealed class GenerateMatchesHandler
    : ICommandHandler<IReadOnlyList<MatchResponse>, GenerateMatchesCommand>
{
    private const int DEFAULT_MATCH_DURATION_MINUTES = 50;

    private readonly IValidator<GenerateMatchesCommand> _validator;
    private readonly IMatchScheduleRepository _matchRepository;
    private readonly ITournamentTeamLookup _teamLookup;
    private readonly ITransactionManager<MatchesModule> _transactionManager;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GenerateMatchesHandler> _logger;

    public GenerateMatchesHandler(
        IValidator<GenerateMatchesCommand> validator,
        IMatchScheduleRepository matchRepository,
        ITournamentTeamLookup teamLookup,
        ITransactionManager<MatchesModule> transactionManager,
        TimeProvider timeProvider,
        ILogger<GenerateMatchesHandler> logger)
    {
        _validator = validator;
        _matchRepository = matchRepository;
        _teamLookup = teamLookup;
        _transactionManager = transactionManager;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<MatchResponse>, Error>> Handle(
        GenerateMatchesCommand command,
        CancellationToken cancellationToken)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToError();
        }

        IReadOnlyList<Guid> teamIds = await _teamLookup.GetActiveTeamIdsAsync(command.TournamentId, cancellationToken);
        if (teamIds.Count < 2)
        {
            return Error.Validation(
                "matches.generate.teams.required",
                "At least two tournament teams are required to generate matches.",
                "tournamentId");
        }

        if (command.GroupsCount > teamIds.Count)
        {
            return Error.Validation(
                "matches.generate.groups.invalid",
                "Groups count cannot be greater than teams count.",
                "groupsCount");
        }

        Result<List<Match>, Error> generateResult = GenerateRoundRobinMatches(command, teamIds);
        if (generateResult.IsFailure)
        {
            return generateResult.Error;
        }

        using ITransactionScope transaction = await _transactionManager.BeginTransactionAsync(cancellationToken);

        if (await _matchRepository.HasMatchesAsync(command.TournamentId, cancellationToken))
        {
            _logger.LogInformation(
                "Match generation skipped because tournament {TournamentId} already has matches",
                command.TournamentId);

            UnitResult<Error> rollbackResult = transaction.Rollback(cancellationToken);
            if (rollbackResult.IsFailure)
            {
                return rollbackResult.Error;
            }

            return Error.Conflict(
                "matches.generate.alreadyExists",
                "Tournament already has matches. Clear or edit existing schedule before generating a new one.",
                "tournamentId");
        }

        UnitResult<Error> addResult = await _matchRepository.AddRangeAsync(generateResult.Value, cancellationToken);
        if (addResult.IsFailure)
        {
            UnitResult<Error> rollbackResult = transaction.Rollback(cancellationToken);
            if (rollbackResult.IsFailure)
            {
                return rollbackResult.Error;
            }

            return addResult.Error;
        }

        UnitResult<Error> saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            UnitResult<Error> rollbackResult = transaction.Rollback(cancellationToken);
            if (rollbackResult.IsFailure)
            {
                return rollbackResult.Error;
            }

            return saveResult.Error;
        }

        UnitResult<Error> commitResult = transaction.Commit(cancellationToken);
        if (commitResult.IsFailure)
        {
            return commitResult.Error;
        }

        _logger.LogInformation(
            "Generated {MatchesCount} matches for tournament {TournamentId}",
            generateResult.Value.Count,
            command.TournamentId);

        return generateResult.Value.Select(ToResponse).ToList();
    }

    private Result<List<Match>, Error> GenerateRoundRobinMatches(
        GenerateMatchesCommand command,
        IReadOnlyList<Guid> teamIds)
    {
        int teamsPerGroup = (int)Math.Ceiling((double)teamIds.Count / command.GroupsCount);
        TimeSpan matchDuration = TimeSpan.FromMinutes(command.MatchDurationMinutes ?? DEFAULT_MATCH_DURATION_MINUTES);
        DateTimeOffset scheduledAt = command.StartAt;
        List<Match> matches = [];

        for (int groupIndex = 0; groupIndex < command.GroupsCount; groupIndex++)
        {
            List<Guid?> groupTeams = teamIds
                .Skip(groupIndex * teamsPerGroup)
                .Take(teamsPerGroup)
                .Cast<Guid?>()
                .ToList();

            if (groupTeams.Count == 0)
            {
                continue;
            }

            if (groupTeams.Count % 2 != 0)
            {
                groupTeams.Add(null);
            }

            int totalRounds = groupTeams.Count - 1;
            for (int round = 1; round <= totalRounds; round++)
            {
                for (int index = 0; index < groupTeams.Count / 2; index++)
                {
                    Guid? homeTeamId = groupTeams[index];
                    Guid? awayTeamId = groupTeams[groupTeams.Count - 1 - index];

                    if (homeTeamId is not null && awayTeamId is not null)
                    {
                        Result<Match, Error> result = Match.Create(
                            command.TournamentId,
                            homeTeamId.Value,
                            awayTeamId.Value,
                            scheduledAt,
                            command.Court,
                            _timeProvider);

                        if (result.IsFailure)
                        {
                            return result.Error;
                        }

                        matches.Add(result.Value);
                        scheduledAt = scheduledAt.Add(matchDuration);
                    }
                }

                RotateTeams(groupTeams);
            }
        }

        if (command.IncludePlayoffTemplates)
        {
            Result<List<Match>, Error> playoffResult = GeneratePlayoffTemplates(command, teamIds.Count, scheduledAt, matchDuration);
            if (playoffResult.IsFailure)
            {
                return playoffResult.Error;
            }

            matches.AddRange(playoffResult.Value);
        }

        return matches;
    }

    private Result<List<Match>, Error> GeneratePlayoffTemplates(
        GenerateMatchesCommand command,
        int teamsCount,
        DateTimeOffset startAt,
        TimeSpan matchDuration)
    {
        int playoffTeamsCount = command.PlayoffTeamsCount ?? GetDefaultPlayoffTeamsCount(teamsCount);
        if (playoffTeamsCount < 2)
        {
            return new List<Match>();
        }

        if (!IsPowerOfTwo(playoffTeamsCount))
        {
            return Error.Validation(
                "matches.generate.playoffTeams.invalid",
                "Playoff teams count must be a power of two.",
                "playoffTeamsCount");
        }

        DateTimeOffset scheduledAt = startAt;
        List<Match> matches = [];
        int roundNumber = 1;
        int gamesInRound = playoffTeamsCount / 2;
        MatchStage stage = GetStage(playoffTeamsCount);

        while (gamesInRound >= 1)
        {
            for (int index = 1; index <= gamesInRound; index++)
            {
                Result<Match, Error> templateResult = Match.CreateTemplate(
                    command.TournamentId,
                    stage,
                    roundNumber,
                    index,
                    scheduledAt,
                    command.Court,
                    GetHomePlaceholder(stage, index, playoffTeamsCount),
                    GetAwayPlaceholder(stage, index, playoffTeamsCount),
                    _timeProvider);

                if (templateResult.IsFailure)
                {
                    return templateResult.Error;
                }

                matches.Add(templateResult.Value);
                scheduledAt = scheduledAt.Add(matchDuration);
            }

            if (stage is MatchStage.SemiFinal)
            {
                Result<Match, Error> thirdPlaceResult = Match.CreateTemplate(
                    command.TournamentId,
                    MatchStage.ThirdPlace,
                    roundNumber + 1,
                    1,
                    scheduledAt,
                    command.Court,
                    "Loser SemiFinal 1",
                    "Loser SemiFinal 2",
                    _timeProvider);

                if (thirdPlaceResult.IsFailure)
                {
                    return thirdPlaceResult.Error;
                }

                matches.Add(thirdPlaceResult.Value);
                scheduledAt = scheduledAt.Add(matchDuration);
            }

            if (gamesInRound == 1)
            {
                break;
            }

            gamesInRound /= 2;
            roundNumber++;
            stage = GetStage(gamesInRound * 2);
        }

        return matches;
    }

    private static int GetDefaultPlayoffTeamsCount(int teamsCount)
    {
        int value = 1;
        while (value * 2 <= teamsCount && value < 16)
        {
            value *= 2;
        }

        return value >= 4 ? value : 2;
    }

    private static bool IsPowerOfTwo(int value) =>
        value > 0 && (value & (value - 1)) == 0;

    private static MatchStage GetStage(int teamsInRound) =>
        teamsInRound switch
        {
            >= 16 => MatchStage.RoundOf16,
            8 => MatchStage.QuarterFinal,
            4 => MatchStage.SemiFinal,
            _ => MatchStage.Final,
        };

    private static string GetHomePlaceholder(MatchStage stage, int position, int playoffTeamsCount) =>
        stage is MatchStage.Final
            ? "Winner SemiFinal 1"
            : $"Seed {position}";

    private static string GetAwayPlaceholder(MatchStage stage, int position, int playoffTeamsCount) =>
        stage is MatchStage.Final
            ? "Winner SemiFinal 2"
            : $"Seed {playoffTeamsCount + 1 - position}";

    private static void RotateTeams(List<Guid?> teams)
    {
        if (teams.Count <= 2)
        {
            return;
        }

        Guid? item = teams[1];
        teams.RemoveAt(1);
        teams.Add(item);
    }

    private static MatchResponse ToResponse(Match match) =>
        new(
            match.Id,
            match.TournamentId,
            match.HomeTournamentTeamId,
            match.AwayTournamentTeamId,
            match.ScheduledAt,
            match.Court,
            match.Stage.ToString(),
            match.RoundNumber,
            match.BracketPosition,
            match.HomePlaceholder,
            match.AwayPlaceholder,
            match.Status.ToString(),
            match.HomeSetsWon,
            match.AwaySetsWon,
            match.WinnerTournamentTeamId,
            []);
}

public sealed class GenerateMatchesCommandValidator : AbstractValidator<GenerateMatchesCommand>
{
    private const int MIN_MATCH_DURATION_MINUTES = 10;
    private const int MAX_MATCH_DURATION_MINUTES = 240;

    public GenerateMatchesCommandValidator()
    {
        RuleFor(command => command.TournamentId)
            .NotEmpty()
            .WithError(Error.Validation(
                "matches.generate.tournament.required",
                "Tournament id is required.",
                "tournamentId"));

        RuleFor(command => command.GroupsCount)
            .GreaterThan(0)
            .WithError(Error.Validation(
                "matches.generate.groups.required",
                "Groups count must be greater than zero.",
                "groupsCount"));

        RuleFor(command => command.MatchDurationMinutes)
            .InclusiveBetween(MIN_MATCH_DURATION_MINUTES, MAX_MATCH_DURATION_MINUTES)
            .When(command => command.MatchDurationMinutes is not null)
            .WithError(Error.Validation(
                "matches.generate.duration.invalid",
                $"Match duration must be between {MIN_MATCH_DURATION_MINUTES} and {MAX_MATCH_DURATION_MINUTES} minutes.",
                "matchDurationMinutes"));

        RuleFor(command => command.PlayoffTeamsCount)
            .GreaterThanOrEqualTo(2)
            .When(command => command.PlayoffTeamsCount is not null)
            .WithError(Error.Validation(
                "matches.generate.playoffTeams.invalid",
                "Playoff teams count must be at least two.",
                "playoffTeamsCount"));
    }
}
