using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchesDbContextFactory : IDesignTimeDbContextFactory<MatchesDbContext>
{
    public MatchesDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VolleyManager")
            ?? "Host=localhost;Port=5433;Database=volley_manager_dev;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

        DbContextOptionsBuilder<MatchesDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "matches"));

        return new MatchesDbContext(optionsBuilder.Options);
    }
}
