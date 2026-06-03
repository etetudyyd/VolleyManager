using CSharpFunctionalExtensions;
using System.Net;
using System.Net.Http.Json;
using Auth.Contracts.Requests;
using Players.Application.Features.Queries;
using Players.Application.Features.UseCases;
using Players.Contracts.Requests;
using Players.Contracts.Responses;
using SharedKernel;
using VolleyManager.IntegrationTests.Infrastructure;

namespace VolleyManager.IntegrationTests.Players;

public sealed class PlayerFeatureTests : VolleyManagerBaseTests
{
    public PlayerFeatureTests(VolleyManagerTestWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreatePlayer_WithValidCommand_CreatesPlayer()
    {
        CreatePlayerCommand command = new(null, " Ivan ", " Petrenko ", new DateOnly(1998, 3, 14), "Libero", "Male", null);

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<CreatePlayerHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Ivan", result.Value.FirstName);
        Assert.Equal("Petrenko", result.Value.LastName);
        Assert.Equal("Libero", result.Value.Position);
        Assert.Equal("Male", result.Value.Gender);
    }

    [Fact]
    public async Task CreatePlayer_WithInvalidPosition_ReturnsValidationError()
    {
        CreatePlayerCommand command = new(null, "Ivan", "Petrenko", null, "Wing", null, null);

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<CreatePlayerHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsFailure);
        Assert.Equal("player.position.invalid", result.Error.Messages[0].Code);
    }

    [Fact]
    public async Task GetPlayerDetails_WithExistingPlayer_ReturnsPlayer()
    {
        Guid playerId = await CreatePlayerValid("Olena", "Shevchenko");

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<GetPlayerDetailsHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(new GetPlayerDetailsQuery(playerId), CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Olena", result.Value.FirstName);
        Assert.Equal("Shevchenko", result.Value.LastName);
    }

    [Fact]
    public async Task GetPlayers_ReturnsPlayersOrderedByLastName()
    {
        await CreatePlayerValid("Second", "Zorenko");
        await CreatePlayerValid("First", "Andrienko");

        PaginationResponse<PlayerResponse> response =
            await ExecuteHandler<GetPlayersHandler, PaginationResponse<PlayerResponse>>(
                handler => handler.Handle(new GetPlayersQuery(new GetPlayersRequest()), CancellationToken.None));

        Assert.Collection(
            response.Items,
            first => Assert.Equal("Andrienko", first.LastName),
            second => Assert.Equal("Zorenko", second.LastName));
        Assert.Equal(2, response.TotalCount);
        Assert.Equal(1, response.Page);
        Assert.Equal(PaginationConstants.DEFAULT_PAGE_SIZE, response.PageSize);
    }

    [Fact]
    public async Task UpdatePlayer_WithExistingPlayer_UpdatesPlayer()
    {
        Guid playerId = await CreatePlayerValid();
        UpdatePlayerCommand command = new(playerId, "Mykola", "Bondar", null, "Universal", "Male", null);

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<UpdatePlayerHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Mykola", result.Value.FirstName);
        Assert.Equal("Bondar", result.Value.LastName);
        Assert.Equal("Universal", result.Value.Position);
    }

    [Fact]
    public async Task UpdateCurrentPlayer_WithChangedIdentityFields_ReturnsBadRequest()
    {
        RegisterUserRequest registerRequest = new(
            "player.identity@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        HttpResponseMessage loginResponse = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registerRequest.Email, registerRequest.Password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        UpdatePlayerRequest initialRequest = new(
            registerRequest.FirstName,
            registerRequest.LastName,
            new DateOnly(1998, 3, 14),
            "Universal",
            "Male",
            185);

        HttpResponseMessage initialResponse = await Client.PutAsJsonAsync("/api/players/me", initialRequest);
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);

        HttpResponseMessage nameResponse = await Client.PutAsJsonAsync(
            "/api/players/me",
            initialRequest with { FirstName = "Ivan" });
        HttpResponseMessage birthDateResponse = await Client.PutAsJsonAsync(
            "/api/players/me",
            initialRequest with { BirthDate = new DateOnly(1999, 1, 1) });
        HttpResponseMessage genderResponse = await Client.PutAsJsonAsync(
            "/api/players/me",
            initialRequest with { Gender = "Female" });

        Assert.Equal(HttpStatusCode.BadRequest, nameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, birthDateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, genderResponse.StatusCode);
    }

    [Fact]
    public async Task DeletePlayer_WithExistingPlayer_RemovesPlayer()
    {
        Guid playerId = await CreatePlayerValid();

        UnitResult<Error> result =
            await ExecuteHandler<DeletePlayerHandler, UnitResult<Error>>(
                handler => handler.Handle(new DeletePlayerCommand(playerId), CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);

        bool exists = await ExecuteInPlayersDb(async dbContext =>
            await dbContext.Players.FindAsync([playerId], CancellationToken.None) is not null);
        Assert.False(exists);
    }
}
