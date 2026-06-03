using System.Net.Http.Json;
using System.Text.Json;
using Auth.Contracts;
using Auth.Contracts.Requests;
using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Security;
using Matches.Infrastructure.Persistence;
using MediaFiles.Infrastructure.Postgres;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Players.Domain;
using Players.Infrastructure.Persistence;
using SharedKernel;
using TournamentTeams.Domain;
using TournamentTeams.Infrastructure.Persistence;
using Tournaments.Domain;
using Tournaments.Infrastructure.Persistence;

namespace VolleyManager.IntegrationTests.Infrastructure;

public abstract class VolleyManagerBaseTests : IClassFixture<VolleyManagerTestWebFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Func<Task> _resetDatabase;

    protected VolleyManagerBaseTests(VolleyManagerTestWebFactory factory)
    {
        Services = factory.Services;
        Client = factory.CreateClient();
        _resetDatabase = factory.ResetDatabaseAsync;
    }

    protected IServiceProvider Services { get; }

    protected HttpClient Client { get; }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _resetDatabase();

    protected async Task<T> ExecuteInTournamentsDb<T>(Func<TournamentsDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        TournamentsDbContext dbContext = scope.ServiceProvider.GetRequiredService<TournamentsDbContext>();
        return await action(dbContext);
    }

    protected async Task<T> ExecuteInAuthDb<T>(Func<AuthDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        AuthDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        return await action(dbContext);
    }

    protected async Task<T> ExecuteInPlayersDb<T>(Func<PlayersDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        PlayersDbContext dbContext = scope.ServiceProvider.GetRequiredService<PlayersDbContext>();
        return await action(dbContext);
    }

    protected async Task<T> ExecuteInTournamentTeamsDb<T>(Func<TournamentTeamsDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        TournamentTeamsDbContext dbContext = scope.ServiceProvider.GetRequiredService<TournamentTeamsDbContext>();
        return await action(dbContext);
    }

    protected async Task<T> ExecuteInMatchesDb<T>(Func<MatchesDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        MatchesDbContext dbContext = scope.ServiceProvider.GetRequiredService<MatchesDbContext>();
        return await action(dbContext);
    }

    protected async Task<T> ExecuteInMediaFilesDb<T>(Func<MediaFilesDbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        MediaFilesDbContext dbContext = scope.ServiceProvider.GetRequiredService<MediaFilesDbContext>();
        return await action(dbContext);
    }

    protected async Task<TResult> ExecuteHandler<THandler, TResult>(Func<THandler, Task<TResult>> action)
        where THandler : notnull
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        THandler handler = scope.ServiceProvider.GetRequiredService<THandler>();
        return await action(handler);
    }

    protected async Task AuthenticateAsAdmin()
    {
        const string password = "SecurePass123";
        string email = $"admin-{Guid.CreateVersion7():N}@example.com";

        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        ApplicationUser user = new()
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "User",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

        IdentityResult createResult = await userManager.CreateAsync(user, password);
        Assert.True(createResult.Succeeded, string.Join(", ", createResult.Errors.Select(error => error.Description)));

        IdentityResult roleResult = await userManager.AddToRoleAsync(user, AuthRoleNames.ADMIN);
        Assert.True(roleResult.Succeeded, string.Join(", ", roleResult.Errors.Select(error => error.Description)));

        HttpResponseMessage loginResponse = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(System.Net.HttpStatusCode.OK, loginResponse.StatusCode);
    }

    protected static async Task<Envelope<T>> ReadEnvelope<T>(HttpResponseMessage response)
    {
        Envelope<T>? envelope = await response.Content.ReadFromJsonAsync<Envelope<T>>(JsonOptions);
        Assert.NotNull(envelope);
        return envelope;
    }

    protected async Task<Guid> CreateTournamentValid(string title = "Kyiv Open", int startsInDays = 7, string tournamentType = "MEN")
    {
        Result<Tournament, Error> result = Tournament.Create(
            title,
            "Test tournament",
            DateTimeOffset.UtcNow.AddDays(startsInDays),
            DateTimeOffset.UtcNow.AddDays(startsInDays + 1),
            DateTimeOffset.UtcNow.AddDays(startsInDays - 1),
            16,
            10,
            2,
            tournamentType,
            100,
            TimeProvider.System);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);

        return await ExecuteInTournamentsDb(async dbContext =>
        {
            await dbContext.Tournaments.AddAsync(result.Value);
            await dbContext.SaveChangesAsync();
            return result.Value.Id;
        });
    }

    protected async Task<Guid> CreatePlayerValid(string firstName = "Ivan", string lastName = "Petrenko", string gender = "Male")
    {
        Result<Player, Error> result = Player.Create(null, firstName, lastName, null, "Setter", gender, null, TimeProvider.System);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);

        return await ExecuteInPlayersDb(async dbContext =>
        {
            await dbContext.Players.AddAsync(result.Value);
            await dbContext.SaveChangesAsync();
            return result.Value.Id;
        });
    }

    protected async Task<Guid> CreateTournamentTeamValid(Guid tournamentId, string name = "Team A", Guid? captainPlayerId = null)
    {
        Result<TournamentTeam, Error> result = TournamentTeam.Create(tournamentId, name, captainPlayerId, TimeProvider.System);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);

        return await ExecuteInTournamentTeamsDb(async dbContext =>
        {
            await dbContext.TournamentTeams.AddAsync(result.Value);
            await dbContext.SaveChangesAsync();
            return result.Value.Id;
        });
    }
}
