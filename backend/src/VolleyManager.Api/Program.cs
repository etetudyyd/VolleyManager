using Framework.Middlewares;
using Framework.OpenApi;
using Matches;
using Players;
using Scalar.AspNetCore;
using TournamentTeams;
using Tournaments;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApiSpec("VolleyManager API", "v1");
builder.Services.AddControllers();
builder.Services.AddTournamentsModule(builder.Configuration);
builder.Services.AddPlayersModule(builder.Configuration);
builder.Services.AddTournamentTeamsModule(builder.Configuration);
builder.Services.AddMatchesModule(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);

WebApplication app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "VolleyManager API";
        options.Theme = ScalarTheme.None;
        options.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }))
    .WithName("HealthCheck")
    .WithTags("System");

app.MapControllers();

await app.RunAsync();

public partial class Program
{
    protected Program()
    {
    }
}
