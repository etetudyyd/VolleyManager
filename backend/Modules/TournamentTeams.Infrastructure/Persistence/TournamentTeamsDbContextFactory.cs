using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamsDbContextFactory : IDesignTimeDbContextFactory<TournamentTeamsDbContext>
{
    public TournamentTeamsDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VolleyManager")
            ?? "Host=localhost;Port=5433;Database=volley_manager_dev;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

        DbContextOptionsBuilder<TournamentTeamsDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "tournament_teams"));

        return new TournamentTeamsDbContext(optionsBuilder.Options);
    }
}
