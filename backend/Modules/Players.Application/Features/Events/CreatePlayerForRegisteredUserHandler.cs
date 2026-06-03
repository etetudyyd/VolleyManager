using Auth.Contracts.Events;
using Core.Database;
using Core.Events;
using CSharpFunctionalExtensions;
using Players.Application.Abstractions;
using Players.Contracts;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.Events;

public sealed class CreatePlayerForRegisteredUserHandler
    : IIntegrationEventHandler<UserRegisteredEvent>
{
    private readonly IPlayersRepository _repository;
    private readonly ITransactionManager<PlayersModule> _transactionManager;
    private readonly TimeProvider _timeProvider;

    public CreatePlayerForRegisteredUserHandler(
        IPlayersRepository repository,
        ITransactionManager<PlayersModule> transactionManager,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _transactionManager = transactionManager;
        _timeProvider = timeProvider;
    }

    public async Task<UnitResult<Error>> Handle(
        UserRegisteredEvent integrationEvent,
        CancellationToken cancellationToken)
    {
        Player? existingPlayer = await _repository.GetByUserIdAsync(integrationEvent.UserId, cancellationToken);
        if (existingPlayer is not null)
        {
            return UnitResult.Success<Error>();
        }

        Result<Player, Error> playerResult = Player.Create(
            integrationEvent.UserId,
            integrationEvent.FirstName,
            integrationEvent.LastName,
            birthDate: null,
            position: null,
            gender: null,
            heightCm: null,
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

        return await _transactionManager.SaveChangesAsync(cancellationToken);
    }
}
