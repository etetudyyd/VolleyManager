using Core.Abstractions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tournaments.Infrastructure;

namespace Tournaments;

public static class ModuleRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddTournamentsModule(IConfiguration configuration)
        {
            services.AddTournamentsApplication();
            services.AddTournamentsInfrastructure(configuration);
            services.AddTournamentsPresentation();

            return services;
        }

        private IServiceCollection AddTournamentsApplication()
        {
            services.AddHandlers(typeof(ModuleRegistration).Assembly);
            services.AddValidatorsFromAssembly(typeof(ModuleRegistration).Assembly);

            return services;
        }

        private IServiceCollection AddTournamentsPresentation()
        {
            services.AddControllers()
                .AddApplicationPart(typeof(ModuleRegistration).Assembly);

            return services;
        }
    }
}
