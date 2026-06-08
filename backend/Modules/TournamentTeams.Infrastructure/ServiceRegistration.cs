using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TournamentTeams.Contracts;
using TournamentTeams.Infrastructure.Persistence;

namespace TournamentTeams.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddTournamentTeamsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("VolleyManager")
            ?? throw new InvalidOperationException("Connection string 'VolleyManager' is missing.");

        services.AddDbContext<TournamentTeamsDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "tournament_teams")));

        services.AddScoped<ITournamentTeamLookup, TournamentTeamLookup>();

        return services;
    }
}
