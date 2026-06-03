using Core.Abstractions;
using Core.Database;
using Core.Validation;
using CSharpFunctionalExtensions;
using FluentValidation;
using Players.Application.Abstractions;
using Players.Contracts;
using Players.Contracts.Requests;
using Players.Contracts.Responses;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.UseCases;

public sealed record UpdatePlayerCommand(
    Guid Id,
    string FirstName,
    string LastName,
    DateOnly? BirthDate,
    string? Position,
    string? Gender,
    int? HeightCm) : ICommand;

public static class UpdatePlayerCommandMapper
{
    public static UpdatePlayerCommand FromRequest(Guid id, UpdatePlayerRequest request) =>
        new(id, request.FirstName, request.LastName, request.BirthDate, request.Position, request.Gender, request.HeightCm);
}

public sealed class UpdatePlayerHandler : ICommandHandler<PlayerResponse, UpdatePlayerCommand>
{
    private readonly IValidator<UpdatePlayerCommand> _validator;
    private readonly IPlayersRepository _repository;
    private readonly ITransactionManager<PlayersModule> _transactionManager;
    private readonly TimeProvider _timeProvider;

    public UpdatePlayerHandler(
        IValidator<UpdatePlayerCommand> validator,
        IPlayersRepository repository,
        ITransactionManager<PlayersModule> transactionManager,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _repository = repository;
        _transactionManager = transactionManager;
        _timeProvider = timeProvider;
    }

    public async Task<Result<PlayerResponse, Error>> Handle(
        UpdatePlayerCommand command,
        CancellationToken cancellationToken = default)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            return validationResult.ToError();
        }

        Player? player = await _repository.GetByIdAsync(command.Id, cancellationToken);
        if (player is null)
        {
            return PlayerErrors.NotFound(command.Id);
        }

        UnitResult<Error> updateResult = player.Update(
            command.FirstName,
            command.LastName,
            command.BirthDate,
            command.Position,
            command.Gender,
            command.HeightCm,
            _timeProvider);

        if (updateResult.IsFailure)
        {
            return updateResult.Error;
        }

        UnitResult<Error> saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            return saveResult.Error;
        }

        return new PlayerResponse(
            player.Id,
            player.UserId,
            player.FirstName,
            player.LastName,
            player.BirthDate,
            player.Position?.ToString(),
            player.Gender?.ToString(),
            player.HeightCm);
    }
}

public sealed class UpdatePlayerCommandValidator : AbstractValidator<UpdatePlayerCommand>
{
    public UpdatePlayerCommandValidator()
    {
        RuleFor(command => command.FirstName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.LastName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Position).MaximumLength(64);
        RuleFor(command => command.Gender).MaximumLength(32);
        RuleFor(command => command.HeightCm).InclusiveBetween(100, 250).When(command => command.HeightCm is not null);
    }
}
