using Core.Database;
using Matches.Application.Abstractions;
using Matches.Contracts;
using Matches.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Matches.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddMatchesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("VolleyManager")
            ?? throw new InvalidOperationException("Connection string 'VolleyManager' is missing.");

        services.AddDbContext<MatchesDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "matches")));

        services.AddScoped<IMatchScheduleRepository, MatchScheduleRepository>();
        services.AddScoped<ITransactionManager<MatchesModule>, MatchesTransactionManager>();

        return services;
    }
}
