using Core.Database;
using MediaFiles.Contracts;
using MediaFiles.Infrastructure.Postgres.Repositories;

namespace MediaFiles.Infrastructure.Postgres;

public static class ServiceRegistration
{
    public static IServiceCollection AddMediaFilesPostgresInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("VolleyManager")
            ?? throw new InvalidOperationException("Connection string 'VolleyManager' is missing.");

        services.AddDbContext<MediaFilesDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "media_files")));

        services.AddScoped<IMediaAssetsRepository, MediaAssetsRepository>();
        services.AddScoped<IReadDbContext>(provider => provider.GetRequiredService<MediaFilesDbContext>());
        services.AddScoped<ITransactionManager<MediaFilesModule>, MediaFilesTransactionManager>();

        return services;
    }
}
