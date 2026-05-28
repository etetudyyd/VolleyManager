using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Players.Application.Abstractions;
using Players.Contracts;
using Players.Infrastructure.Persistence;

namespace Players.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddPlayersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("VolleyManager")
            ?? throw new InvalidOperationException("Connection string 'VolleyManager' is missing.");

        services.AddDbContext<PlayersDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "players")));

        services.AddScoped<IPlayersRepository, PlayersRepository>();
        services.AddScoped<IPlayersReadDbContext>(provider => provider.GetRequiredService<PlayersDbContext>());
        services.AddScoped<Core.Database.ITransactionManager<PlayersModule>, PlayersTransactionManager>();

        return services;
    }
}
