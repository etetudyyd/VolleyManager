using Microsoft.EntityFrameworkCore;
using Tournaments.Application.Abstractions;
using Tournaments.Domain;

namespace Tournaments.Infrastructure.Persistence;

public sealed class TournamentsDbContext : DbContext, IReadDbContext
{
    public TournamentsDbContext(DbContextOptions<TournamentsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tournament> Tournaments => Set<Tournament>();

    public IQueryable<Tournament> TournamentsRead => Set<Tournament>().AsQueryable().AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("tournaments");
        modelBuilder.ApplyConfiguration(new TournamentConfiguration());
    }
}
