using Core.Abstractions;
using Auth.Infrastructure.Persistence;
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
using VolleyManager.Api.Development;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApiSpec("VolleyManager API", "v1");
builder.Services.AddControllers();
builder.Services.AddInProcessIntegrationEvents();
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddTournamentsModule(builder.Configuration);
builder.Services.AddPlayersModule(builder.Configuration);
builder.Services.AddTournamentTeamsModule(builder.Configuration);
builder.Services.AddMatchesModule(builder.Configuration);
builder.Services.AddMediaFilesModule(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);

WebApplication app = builder.Build();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<TournamentsDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<PlayersDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<TournamentTeamsDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<MatchesDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<MediaFilesDbContext>().Database.MigrateAsync();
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

app.MapControllers();

await app.RunAsync();

namespace VolleyManager.Api
{
    public partial class Program
    {
        protected Program()
        {
        }
    }
}
