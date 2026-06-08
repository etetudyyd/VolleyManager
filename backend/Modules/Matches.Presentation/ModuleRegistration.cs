using Core.Abstractions;
using FluentValidation;
using Matches.Application.Features.GenerateMatches;
using Matches.Infrastructure;
using Matches.Presentation.Controllers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Matches.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddMatchesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMatchesApplication();
        services.AddMatchesInfrastructure(configuration);
        services.AddMatchesPresentation();
        return services;
    }

    private static IServiceCollection AddMatchesApplication(this IServiceCollection services)
    {
        services.AddHandlers(typeof(GenerateMatchesCommand).Assembly);
        services.AddValidatorsFromAssembly(typeof(GenerateMatchesCommand).Assembly);

        return services;
    }

    private static IServiceCollection AddMatchesPresentation(this IServiceCollection services)
    {
        services.AddControllers().AddApplicationPart(typeof(MatchesController).Assembly);

        return services;
    }
}
