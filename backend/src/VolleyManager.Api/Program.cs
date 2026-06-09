using Core.Abstractions;
using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Security;
using Framework.Middlewares;
using Framework.OpenApi;
using Matches.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using MediaFiles.Infrastructure.Postgres;
using MediaFiles.Presentation;
using Matches.Presentation;
using Players.Infrastructure.Persistence;
using Players.Presentation;
using Scalar.AspNetCore;
using Tournaments.Presentation;
using TournamentTeams.Presentation;
using TournamentTeams.Infrastructure.Persistence;
using Tournaments.Infrastructure.Persistence;
using Auth.Presentation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using VolleyManager.Api.Development;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddOpenApiSpec("VolleyManager API", "v1");
builder.Services.AddControllers();
builder.Services.AddInProcessIntegrationEvents();
builder.Services.AddHealthChecks();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

string dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, ".keys", "data-protection");
Directory.CreateDirectory(dataProtectionKeysPath);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddTournamentsModule(builder.Configuration);
builder.Services.AddPlayersModule(builder.Configuration);
builder.Services.AddTournamentTeamsModule(builder.Configuration);
builder.Services.AddMatchesModule(builder.Configuration);
builder.Services.AddMediaFilesModule(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);

WebApplication app = builder.Build();

if (ShouldApplyMigrationsOnStartup(app))
{
    await ApplyDatabaseMigrationsAsync(app);
}

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    await AuthRoleSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
    if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
    {
        await DevelopmentAdminSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
    }
}

app.UseForwardedHeaders();
if (app.Environment.IsProduction())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "VolleyManager API";
        options.Theme = ScalarTheme.None;
        options.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });

    app.MapDemoDataSeedEndpoint();
}

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }))
    .WithName("HealthCheck")
    .WithTags("System");

app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy" }))
    .WithName("ApiHealthCheck")
    .WithTags("System");

app.MapHealthChecks("/health/live")
    .WithName("LiveHealthCheck")
    .WithTags("System");

MapReadyHealthCheck(app, "/health/ready", "ReadyHealthCheck");
MapReadyHealthCheck(app, "/api/health/ready", "ApiReadyHealthCheck");

app.MapControllers();

await app.RunAsync();

static bool ShouldApplyMigrationsOnStartup(WebApplication app) =>
    app.Configuration.GetValue<bool?>("Database:ApplyMigrationsOnStartup") ?? !app.Environment.IsProduction();

static async Task ApplyDatabaseMigrationsAsync(WebApplication app)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();

    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<TournamentsDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<PlayersDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<TournamentTeamsDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<MatchesDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<MediaFilesDbContext>().Database.MigrateAsync();
}

static void MapReadyHealthCheck(WebApplication app, string pattern, string name)
{
    app.MapGet(pattern, async (
        AuthDbContext authDbContext,
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        MediaFilesDbContext mediaFilesDbContext,
        CancellationToken cancellationToken) =>
    {
        bool canConnect =
            await authDbContext.Database.CanConnectAsync(cancellationToken)
            && await tournamentsDbContext.Database.CanConnectAsync(cancellationToken)
            && await playersDbContext.Database.CanConnectAsync(cancellationToken)
            && await tournamentTeamsDbContext.Database.CanConnectAsync(cancellationToken)
            && await matchesDbContext.Database.CanConnectAsync(cancellationToken)
            && await mediaFilesDbContext.Database.CanConnectAsync(cancellationToken);

        return canConnect
            ? Results.Ok(new { status = "Ready" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    })
        .WithName(name)
        .WithTags("System");
}

namespace VolleyManager.Api
{
    public partial class Program
    {
        protected Program()
        {
        }
    }
}
