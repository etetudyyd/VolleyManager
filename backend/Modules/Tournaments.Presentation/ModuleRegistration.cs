using Core.Abstractions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tournaments.Application.Features.UseCases;
using Tournaments.Infrastructure;
using Tournaments.Presentation.Controllers;

namespace Tournaments.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddTournamentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddTournamentsApplication();
        services.AddTournamentsInfrastructure(configuration);
        services.AddTournamentsPresentation();

        return services;
    }

    private static IServiceCollection AddTournamentsApplication(this IServiceCollection services)
    {
        services.AddHandlers(typeof(CreateTournamentCommand).Assembly);
        services.AddValidatorsFromAssembly(typeof(CreateTournamentCommand).Assembly);

        return services;
    }

    private static IServiceCollection AddTournamentsPresentation(this IServiceCollection services)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(TournamentsController).Assembly);

        return services;
    }
}
