using MediaFiles.Infrastructure.S3.BackgroundServices;

namespace MediaFiles.Infrastructure.S3;

public static class DependencyInjectionS3Extensions
{
    public static IServiceCollection AddS3(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<S3Options>(configuration.GetSection(nameof(S3Options)));

        services.AddScoped<IS3Provider, S3Provider>();

        services.AddSingleton<IAmazonS3>(sp =>
        {
            S3Options s3Options = sp.GetRequiredService<IOptions<S3Options>>().Value;
            IHostEnvironment environment = sp.GetRequiredService<IHostEnvironment>();
            ValidateS3Options(s3Options, environment);

            var config = new AmazonS3Config
            {
                ServiceURL = s3Options.Endpoint,
                UseHttp = !s3Options.WithSsl,
                ForcePathStyle = true,
            };

            return new AmazonS3Client(s3Options.AccessKey, s3Options.SecretKey, config);
        });

        services.AddHostedService<S3BucketInitializationService>();

        services.AddTransient<IChunkSizeCalculator, ChunkSizeCalculator>();

        return services;
    }

    private static void ValidateS3Options(S3Options options, IHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(options.Endpoint)
            || !Uri.IsWellFormedUriString(options.Endpoint, UriKind.Absolute))
        {
            throw new InvalidOperationException("S3Options:Endpoint must be an absolute URL.");
        }

        if (string.IsNullOrWhiteSpace(options.AccessKey))
        {
            throw new InvalidOperationException("S3Options:AccessKey is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new InvalidOperationException("S3Options:SecretKey is required.");
        }

        if (environment.IsProduction()
            && (string.Equals(options.AccessKey, "minioadmin", StringComparison.Ordinal)
                || string.Equals(options.SecretKey, "minioadmin", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Default MinIO credentials cannot be used in production.");
        }
    }
}
