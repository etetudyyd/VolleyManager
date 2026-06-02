using Microsoft.EntityFrameworkCore;
using TournamentTeams.Domain;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamsDbContext : DbContext
{
    public TournamentTeamsDbContext(DbContextOptions<TournamentTeamsDbContext> options)
        : base(options)
    {
    }

    public DbSet<TournamentTeam> TournamentTeams => Set<TournamentTeam>();

    public DbSet<TournamentTeamPlayer> TournamentTeamPlayers => Set<TournamentTeamPlayer>();

    public DbSet<TournamentTeamJoinRequest> TournamentTeamJoinRequests => Set<TournamentTeamJoinRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("tournament_teams");
        modelBuilder.ApplyConfiguration(new TournamentTeamConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentTeamPlayerConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentTeamJoinRequestConfiguration());
    }
}
