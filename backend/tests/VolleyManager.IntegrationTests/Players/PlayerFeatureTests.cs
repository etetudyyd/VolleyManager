using CSharpFunctionalExtensions;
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
        CreatePlayerCommand command = new(null, " Ivan ", " Petrenko ", new DateOnly(1998, 3, 14), "Libero");

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<CreatePlayerHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Ivan", result.Value.FirstName);
        Assert.Equal("Petrenko", result.Value.LastName);
        Assert.Equal("Libero", result.Value.Position);
    }

    [Fact]
    public async Task CreatePlayer_WithInvalidPosition_ReturnsValidationError()
    {
        CreatePlayerCommand command = new(null, "Ivan", "Petrenko", null, "Wing");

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
        UpdatePlayerCommand command = new(playerId, "Mykola", "Bondar", null, "Universal");

        Result<PlayerResponse, Error> result =
            await ExecuteHandler<UpdatePlayerHandler, Result<PlayerResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Mykola", result.Value.FirstName);
        Assert.Equal("Bondar", result.Value.LastName);
        Assert.Equal("Universal", result.Value.Position);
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
