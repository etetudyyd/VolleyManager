using System;
using System.Threading;
using System.Threading.Tasks;
using Core.Abstractions;
using Core.Database;
using Core.Validation;
using CSharpFunctionalExtensions;
using FluentValidation;
using Microsoft.Extensions.Logging;
using SharedKernel;
using Tournaments.Application.Abstractions;
using Tournaments.Contracts;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;

namespace Tournaments.Application.Features.CreateTournament;

public sealed class CreateTournamentHandler
    : ICommandHandler<CreateTournamentResponse, CreateTournamentCommand>
{
    private readonly IValidator<CreateTournamentCommand> _validator;
    private readonly ITournamentRepository _repository;
    private readonly ITransactionManager<TournamentsModule> _transactionManager;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CreateTournamentHandler> _logger;

    public CreateTournamentHandler(
        IValidator<CreateTournamentCommand> validator,
        ITournamentRepository repository,
        ITransactionManager<TournamentsModule> transactionManager,
        TimeProvider timeProvider,
        ILogger<CreateTournamentHandler> logger)
    {
        _validator = validator;
        _repository = repository;
        _transactionManager = transactionManager;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<CreateTournamentResponse, Error>> Handle(
        CreateTournamentCommand command,
        CancellationToken cancellationToken)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            _logger.LogInformation(
                "Create tournament request validation failed for title {TournamentTitle}",
                command.Title);

            return validationResult.ToError();
        }

        _logger.LogInformation(
            "Creating tournament with title {TournamentTitle} and starts at {StartsAt}",
            command.Title,
            command.StartsAt);

        (_, bool isFailure, Tournament? tournament, Error? error) = Tournament.Create(
            command.Title,
            command.Description,
            command.StartsAt,
            command.EndsAt,
            command.RegistrationDeadline,
            command.MaxTeams,
            command.MaxPlayersPerTeam,
            command.MaxGroupsPerTeam,
            command.TournamentType,
            command.RegistrationFee,
            _timeProvider);

        if (isFailure)
        {
            _logger.LogInformation(
                "Tournament domain validation failed for title {TournamentTitle}",
                command.Title);

            return error;
        }

        if (await _repository.SlugExistsAsync(tournament.Slug.Value, cancellationToken))
        {
            _logger.LogInformation(
                "Tournament slug conflict detected for slug {TournamentSlug}",
                tournament.Slug.Value);

            return TournamentErrors.SlugConflict(tournament.Slug.Value);
        }

        Result<Guid, Error> addResult = await _repository.AddAsync(tournament, cancellationToken);
        if (addResult.IsFailure)
        {
            _logger.LogError(
                "Failed to stage tournament {TournamentId} with slug {TournamentSlug}",
                tournament.Id,
                tournament.Slug.Value);

            return addResult.Error;
        }

        UnitResult<Error> saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailure)
        {
            _logger.LogError(
                "Failed to persist tournament {TournamentId} with slug {TournamentSlug}",
                tournament.Id,
                tournament.Slug.Value);

            return saveResult.Error;
        }

        _logger.LogInformation(
            "Tournament {TournamentId} with slug {TournamentSlug} created",
            tournament.Id,
            tournament.Slug.Value);

        return new CreateTournamentResponse(tournament.Id, tournament.Slug.Value);
    }

}
