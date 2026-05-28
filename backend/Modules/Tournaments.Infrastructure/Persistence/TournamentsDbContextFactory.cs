using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tournaments.Infrastructure.Persistence;

public sealed class TournamentsDbContextFactory : IDesignTimeDbContextFactory<TournamentsDbContext>
{
    public TournamentsDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VolleyManager")
            ?? "Host=localhost;Port=5433;Database=volley_manager_dev;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

        DbContextOptionsBuilder<TournamentsDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "tournaments"));

        return new TournamentsDbContext(optionsBuilder.Options);
    }
}
