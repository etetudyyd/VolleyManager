using Matches.Domain;
using Microsoft.EntityFrameworkCore;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchesDbContext : DbContext
{
    public MatchesDbContext(DbContextOptions<MatchesDbContext> options)
        : base(options)
    {
    }

    public DbSet<Match> Matches => Set<Match>();

    public DbSet<MatchSet> MatchSets => Set<MatchSet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("matches");
        modelBuilder.ApplyConfiguration(new MatchConfiguration());
        modelBuilder.ApplyConfiguration(new MatchSetConfiguration());
    }
}
