using Core.Abstractions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Players.Application.Features.UseCases;
using Players.Infrastructure;
using Players.Presentation.Controllers;

namespace Players.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddPlayersModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHandlers(typeof(CreatePlayerCommand).Assembly);
        services.AddValidatorsFromAssembly(typeof(CreatePlayerCommand).Assembly);
        services.AddPlayersInfrastructure(configuration);
        services.AddControllers().AddApplicationPart(typeof(PlayersController).Assembly);

        return services;
    }
}
