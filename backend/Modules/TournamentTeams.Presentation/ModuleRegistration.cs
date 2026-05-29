using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TournamentTeams.Infrastructure;
using TournamentTeams.Presentation.Controllers;

namespace TournamentTeams.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddTournamentTeamsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTournamentTeamsInfrastructure(configuration);
        services.AddControllers().AddApplicationPart(typeof(TournamentTeamsController).Assembly);
        return services;
    }
}
