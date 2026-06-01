using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Players.Application.Abstractions;
using Players.Domain;
using SharedKernel;

namespace Players.Infrastructure.Persistence;

public sealed class PlayersRepository : IPlayersRepository
{
    private readonly PlayersDbContext _dbContext;

    public PlayersRepository(PlayersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Players.FirstOrDefaultAsync(player => player.Id == id, cancellationToken);

    public Task<Player?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        _dbContext.Players.FirstOrDefaultAsync(player => player.UserId == userId, cancellationToken);

    public async Task<Result<Guid, Error>> AddAsync(Player player, CancellationToken cancellationToken)
    {
        await _dbContext.Players.AddAsync(player, cancellationToken);
        return player.Id;
    }

    public void Remove(Player player) => _dbContext.Players.Remove(player);
}
