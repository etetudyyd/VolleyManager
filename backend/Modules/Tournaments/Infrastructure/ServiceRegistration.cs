using Core.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tournaments.Application.Abstractions;
using Tournaments.Infrastructure.Persistence;

namespace Tournaments.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddTournamentsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("VolleyManager")
            ?? throw new InvalidOperationException("Connection string 'VolleyManager' is missing.");

        services.AddDbContext<TournamentsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ITournamentRepository, TournamentRepository>();
        services.AddScoped<IReadDbContext>(provider => provider.GetRequiredService<TournamentsDbContext>());
        services.AddScoped<ITransactionManager, TournamentsTransactionManager>();

        return services;
    }
}
