using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Security;
using System.Data.Common;
using Matches.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using MediaFiles.Infrastructure.Postgres;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Players.Infrastructure.Persistence;
using Respawn;
using Testcontainers.PostgreSql;
using TournamentTeams.Infrastructure.Persistence;
using Tournaments.Infrastructure.Persistence;
using VolleyManager.Api;

namespace VolleyManager.IntegrationTests.Infrastructure;

public sealed class VolleyManagerTestWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("volley_manager_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private Respawner _respawner = null!;
    private DbConnection _dbConnection = null!;

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TournamentsDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<PlayersDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<TournamentTeamsDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<MatchesDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<MediaFilesDbContext>().Database.MigrateAsync();
        await AuthRoleSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());

        _dbConnection = new NpgsqlConnection(_dbContainer.GetConnectionString());
        await _dbConnection.OpenAsync();

        await InitializeRespawner();
    }

    public new async Task DisposeAsync()
    {
        if (_dbConnection is not null)
        {
            await _dbConnection.CloseAsync();
            await _dbConnection.DisposeAsync();
        }

        await _dbContainer.StopAsync();
        await _dbContainer.DisposeAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await _respawner.ResetAsync(_dbConnection);
        await SeedRolesAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            Dictionary<string, string?> configuration = new(StringComparer.Ordinal)
            {
                ["ConnectionStrings:VolleyManager"] = _dbContainer.GetConnectionString(),
            };

            configurationBuilder.AddInMemoryCollection(configuration);
        });

        builder.ConfigureServices(services =>
        {
            string connectionString = _dbContainer.GetConnectionString();

            ReplaceDbContext<TournamentsDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "tournaments")));
            ReplaceDbContext<AuthDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "auth")));
            ReplaceDbContext<PlayersDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "players")));
            ReplaceDbContext<TournamentTeamsDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "tournament_teams")));
            ReplaceDbContext<MatchesDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "matches")));
            ReplaceDbContext<MediaFilesDbContext>(
                services,
                options => options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__ef_migrations_history", "media_files")));
        });
    }

    private async Task InitializeRespawner()
    {
        _respawner = await Respawner.CreateAsync(
            _dbConnection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude =
                [
                    "matches",
                    "auth",
                    "players",
                    "tournament_teams",
                    "tournaments",
                    "media_files",
                ],
            });
    }

    private async Task SeedRolesAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await AuthRoleSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
    }

    private static void ReplaceDbContext<TContext>(
        IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
        where TContext : DbContext
    {
        services.RemoveAll<TContext>();
        services.RemoveAll<DbContextOptions<TContext>>();
        services.AddDbContext<TContext>(configureOptions);
    }
}
