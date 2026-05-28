using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Players.Infrastructure.Persistence;

public sealed class PlayersDbContextFactory : IDesignTimeDbContextFactory<PlayersDbContext>
{
    public PlayersDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VolleyManager")
            ?? "Host=localhost;Port=5433;Database=volley_manager_dev;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

        DbContextOptionsBuilder<PlayersDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "players"));

        return new PlayersDbContext(optionsBuilder.Options);
    }
}
