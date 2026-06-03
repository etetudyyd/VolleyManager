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

public sealed record CreatePlayerCommand(
    Guid? UserId,
    string FirstName,
    string LastName,
    DateOnly? BirthDate,
    string? Position,
    string? Gender,
    int? HeightCm) : ICommand;

public static class CreatePlayerCommandMapper
{
    public static CreatePlayerCommand FromRequest(CreatePlayerRequest request) =>
        new(request.UserId, request.FirstName, request.LastName, request.BirthDate, request.Position, request.Gender, request.HeightCm);
}

public sealed class CreatePlayerHandler : ICommandHandler<PlayerResponse, CreatePlayerCommand>
{
    private readonly IValidator<CreatePlayerCommand> _validator;
    private readonly IPlayersRepository _repository;
    private readonly ITransactionManager<PlayersModule> _transactionManager;
    private readonly TimeProvider _timeProvider;

    public CreatePlayerHandler(
        IValidator<CreatePlayerCommand> validator,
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
        CreatePlayerCommand command,
        CancellationToken cancellationToken = default)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            return validationResult.ToError();
        }

        Result<Player, Error> playerResult = Player.Create(
            command.UserId,
            command.FirstName,
            command.LastName,
            command.BirthDate,
            command.Position,
            command.Gender,
            command.HeightCm,
            _timeProvider);

        if (playerResult.IsFailure)
        {
            return playerResult.Error;
        }

        Result<Guid, Error> addResult = await _repository.AddAsync(playerResult.Value, cancellationToken);
        if (addResult.IsFailure)
        {
            return addResult.Error;
        }

        UnitResult<Error> saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            return saveResult.Error;
        }

        Player player = playerResult.Value;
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

public sealed class CreatePlayerCommandValidator : AbstractValidator<CreatePlayerCommand>
{
    public CreatePlayerCommandValidator()
    {
        RuleFor(command => command.FirstName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.LastName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Position).MaximumLength(64);
        RuleFor(command => command.Gender).MaximumLength(32);
        RuleFor(command => command.HeightCm).InclusiveBetween(100, 250).When(command => command.HeightCm is not null);
    }
}
