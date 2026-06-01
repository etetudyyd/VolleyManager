using MediaFiles.Application;
using MediaFiles.Application.Features.Commands.Upload;
using MediaFiles.Infrastructure.Postgres;
using MediaFiles.Infrastructure.S3;
using MediaFiles.Presentation.Controllers;

namespace MediaFiles.Presentation;

public static class ModuleRegistration
{
    public static IServiceCollection AddMediaFilesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMediaFilesApplication();
        services.AddMediaFilesPostgresInfrastructure(configuration);
        services.AddS3(configuration);
        services.AddMediaFilesPresentation();

        return services;
    }

    private static IServiceCollection AddMediaFilesPresentation(this IServiceCollection services)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(MediaFilesController).Assembly);

        return services;
    }
}
