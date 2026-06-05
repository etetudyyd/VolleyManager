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
    string? Court) : ICommand;

public static class GenerateMatchesCommandMapper
{
    public static GenerateMatchesCommand FromRequest(GenerateMatchesRequest request)
    {
        return new GenerateMatchesCommand(
            request.TournamentId,
            request.StartAt,
            request.GroupsCount,
            request.MatchDurationMinutes,
            request.Court);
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

        return matches;
    }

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
    }
}
