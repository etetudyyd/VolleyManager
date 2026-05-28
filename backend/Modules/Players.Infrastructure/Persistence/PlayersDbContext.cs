using Microsoft.EntityFrameworkCore;
using Players.Application.Abstractions;
using Players.Domain;

namespace Players.Infrastructure.Persistence;

public sealed class PlayersDbContext : DbContext, IPlayersReadDbContext
{
    public PlayersDbContext(DbContextOptions<PlayersDbContext> options)
        : base(options)
    {
    }

    public DbSet<Player> Players => Set<Player>();

    public IQueryable<Player> PlayersRead => Players.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("players");
        modelBuilder.ApplyConfiguration(new PlayerConfiguration());
    }
}
