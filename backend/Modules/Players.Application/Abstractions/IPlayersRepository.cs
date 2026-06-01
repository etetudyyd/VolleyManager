using CSharpFunctionalExtensions;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Abstractions;

public interface IPlayersRepository
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Player?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<Guid, Error>> AddAsync(Player player, CancellationToken cancellationToken);

    void Remove(Player player);
}
