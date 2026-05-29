using Core.Abstractions;
using Core.Database;
using CSharpFunctionalExtensions;
using Players.Application.Abstractions;
using Players.Contracts;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.UseCases;

public sealed record DeletePlayerCommand(Guid Id) : ICommand;

public sealed class DeletePlayerHandler : ICommandHandler<DeletePlayerCommand>
{
    private readonly IPlayersRepository _repository;
    private readonly ITransactionManager<PlayersModule> _transactionManager;

    public DeletePlayerHandler(
        IPlayersRepository repository,
        ITransactionManager<PlayersModule> transactionManager)
    {
        _repository = repository;
        _transactionManager = transactionManager;
    }

    public async Task<UnitResult<Error>> Handle(
        DeletePlayerCommand command,
        CancellationToken cancellationToken = default)
    {
        Player? player = await _repository.GetByIdAsync(command.Id, cancellationToken);
        if (player is null)
        {
            return PlayerErrors.NotFound(command.Id);
        }

        _repository.Remove(player);
        return await _transactionManager.SaveChangesAsync(cancellationToken);
    }
}
