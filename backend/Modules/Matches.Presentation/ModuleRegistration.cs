using Matches.Infrastructure;
using Matches.Presentation.Controllers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Matches.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddMatchesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMatchesInfrastructure(configuration);
        services.AddControllers().AddApplicationPart(typeof(MatchesController).Assembly);
        return services;
    }
}
