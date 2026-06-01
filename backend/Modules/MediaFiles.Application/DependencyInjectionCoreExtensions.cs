namespace MediaFiles.Application;

public static class DependencyInjectionCoreExtensions
{
    public static IServiceCollection AddMediaFilesApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(
            typeof(DependencyInjectionCoreExtensions).Assembly,
            includeInternalTypes: true);

        var assembly = typeof(DependencyInjectionCoreExtensions).Assembly;

        services.Scan(scan => scan.FromAssemblies(assembly)
                .AddClasses(classes => classes
                    .AssignableToAny(
                        typeof(ICommandHandler<,>),
                        typeof(ICommandHandler<>),
                        typeof(IQueryHandler<,>),
                        typeof(IQueryHandlerWithResult<,>)))
                .AsSelfWithInterfaces()
                .WithScopedLifetime());

        return services;
    }
}
