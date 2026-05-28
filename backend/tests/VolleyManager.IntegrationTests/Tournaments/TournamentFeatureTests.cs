using CSharpFunctionalExtensions;
using SharedKernel;
using Tournaments.Application.Features.CreateTournament;
using Tournaments.Application.Features.GetTournamentDetails;
using Tournaments.Application.Features.GetTournaments;
using Tournaments.Contracts.Responses;
using VolleyManager.IntegrationTests.Infrastructure;

namespace VolleyManager.IntegrationTests.Tournaments;

public sealed class TournamentFeatureTests : VolleyManagerBaseTests
{
    public TournamentFeatureTests(VolleyManagerTestWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreateTournament_WithValidCommand_CreatesTournament()
    {
        CreateTournamentCommand command = CreateValidCreateTournamentCommand("Lviv Spring Cup");

        Result<CreateTournamentResponse, Error> result =
            await ExecuteHandler<CreateTournamentHandler, Result<CreateTournamentResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal("lviv-spring-cup", result.Value.Slug);
    }

    [Fact]
    public async Task CreateTournament_WithDuplicateSlug_ReturnsConflict()
    {
        CreateTournamentCommand command = CreateValidCreateTournamentCommand("Odesa Open");

        Result<CreateTournamentResponse, Error> firstResult =
            await ExecuteHandler<CreateTournamentHandler, Result<CreateTournamentResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));
        Result<CreateTournamentResponse, Error> secondResult =
            await ExecuteHandler<CreateTournamentHandler, Result<CreateTournamentResponse, Error>>(
                handler => handler.Handle(command, CancellationToken.None));

        Assert.True(firstResult.IsSuccess, firstResult.IsFailure ? firstResult.Error.GetMessage() : string.Empty);
        Assert.True(secondResult.IsFailure);
        Assert.Equal("tournament.slug.conflict", secondResult.Error.Messages[0].Code);
    }

    [Fact]
    public async Task GetTournamentDetails_WithExistingSlug_ReturnsTournament()
    {
        await CreateTournamentValid("Kharkiv Open");

        Result<TournamentDetailsResponse, Error> result =
            await ExecuteHandler<GetTournamentDetailsHandler, Result<TournamentDetailsResponse, Error>>(
                handler => handler.Handle(new GetTournamentDetailsQuery("kharkiv-open"), CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Kharkiv Open", result.Value.Title);
        Assert.Equal("kharkiv-open", result.Value.Slug);
    }

    [Fact]
    public async Task GetTournamentDetails_WithMissingSlug_ReturnsNotFound()
    {
        Result<TournamentDetailsResponse, Error> result =
            await ExecuteHandler<GetTournamentDetailsHandler, Result<TournamentDetailsResponse, Error>>(
                handler => handler.Handle(new GetTournamentDetailsQuery("missing-open"), CancellationToken.None));

        Assert.True(result.IsFailure);
        Assert.Equal("tournament.notFound", result.Error.Messages[0].Code);
    }

    [Fact]
    public async Task GetTournaments_ReturnsCreatedTournaments()
    {
        await CreateTournamentValid("Dnipro Open");

        GetTournamentsResponse response =
            await ExecuteHandler<GetTournamentsHandler, GetTournamentsResponse>(
                handler => handler.Handle(new GetTournamentsQuery(), CancellationToken.None));

        Assert.Contains(response.Items, item => item.Title == "Dnipro Open");
    }

    private static CreateTournamentCommand CreateValidCreateTournamentCommand(string title) =>
        new(
            title,
            "Test tournament",
            DateTimeOffset.UtcNow.AddDays(7),
            DateTimeOffset.UtcNow.AddDays(8),
            DateTimeOffset.UtcNow.AddDays(6),
            16,
            10,
            2,
            "MIX",
            100);
}
