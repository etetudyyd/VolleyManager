using Auth.Application.Features.UseCases;
using Auth.Infrastructure;
using Auth.Presentation.Controllers;
using Core.Abstractions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Auth.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHandlers(typeof(RegisterUserCommand).Assembly);
        services.AddValidatorsFromAssembly(typeof(RegisterUserCommand).Assembly);
        services.AddAuthInfrastructure(configuration);
        services.AddControllers().AddApplicationPart(typeof(AuthController).Assembly);

        return services;
    }
}
