using Microsoft.EntityFrameworkCore.Design;

namespace MediaFiles.Infrastructure.Postgres;

public sealed class MediaFilesDbContextFactory : IDesignTimeDbContextFactory<MediaFilesDbContext>
{
    public MediaFilesDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VolleyManager")
            ?? "Host=localhost;Port=5433;Database=volley_manager_dev;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

        DbContextOptionsBuilder<MediaFilesDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "media_files"));

        return new MediaFilesDbContext(optionsBuilder.Options);
    }
}
