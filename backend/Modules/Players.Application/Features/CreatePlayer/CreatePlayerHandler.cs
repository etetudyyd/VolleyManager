using Core.Abstractions;
using Core.Database;
using Core.Validation;
using CSharpFunctionalExtensions;
using FluentValidation;
using Players.Application.Abstractions;
using Players.Contracts;
using Players.Contracts.Responses;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.CreatePlayer;

public sealed class CreatePlayerHandler : ICommandHandler<PlayerResponse, CreatePlayerCommand>
{
    private readonly IValidator<CreatePlayerCommand> _validator;
    private readonly IPlayersRepository _repository;
    private readonly ITransactionManager<PlayersModule> _transactionManager;
    private readonly TimeProvider _timeProvider;

    public CreatePlayerHandler(IValidator<CreatePlayerCommand> validator, IPlayersRepository repository, ITransactionManager<PlayersModule> transactionManager, TimeProvider timeProvider)
    {
        _validator = validator;
        _repository = repository;
        _transactionManager = transactionManager;
        _timeProvider = timeProvider;
    }

    public async Task<Result<PlayerResponse, Error>> Handle(CreatePlayerCommand command, CancellationToken cancellationToken = default)
    {
        FluentValidation.Results.ValidationResult validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToError();
        }

        Result<Player, Error> playerResult = Player.Create(command.UserId, command.FirstName, command.LastName, command.BirthDate, command.Position, _timeProvider);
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
        return new PlayerResponse(player.Id, player.UserId, player.FirstName, player.LastName, player.BirthDate, player.Position?.ToString());
    }
}
