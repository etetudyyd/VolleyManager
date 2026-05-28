using Players.Domain;

namespace Players.Application.Abstractions;

public interface IPlayersReadDbContext
{
    IQueryable<Player> PlayersRead { get; }
}
