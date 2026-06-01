using CSharpFunctionalExtensions;
using System.Globalization;
using SharedKernel;
using Tournaments.Application.Features.Queries;
using Tournaments.Application.Features.UseCases;
using Tournaments.Contracts.Requests;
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
        Assert.Equal(ToTournamentSlug(command.StartsAt), result.Value.Slug);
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
        const int startsInDays = 9;
        await CreateTournamentValid("Kharkiv Open", startsInDays);
        string slug = ToTournamentSlug(DateTimeOffset.UtcNow.AddDays(startsInDays));

        Result<TournamentDetailsResponse, Error> result =
            await ExecuteHandler<GetTournamentDetailsHandler, Result<TournamentDetailsResponse, Error>>(
                handler => handler.Handle(new GetTournamentDetailsQuery(slug), CancellationToken.None));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.GetMessage() : string.Empty);
        Assert.Equal("Kharkiv Open", result.Value.Title);
        Assert.Equal(slug, result.Value.Slug);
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

        PaginationResponse<TournamentListItemResponse> response =
            await ExecuteHandler<GetTournamentsHandler, PaginationResponse<TournamentListItemResponse>>(
                handler => handler.Handle(new GetTournamentsQuery(new GetTournamentsRequest()), CancellationToken.None));

        Assert.Contains(response.Items, item => item.Title == "Dnipro Open");
        Assert.True(response.TotalCount >= 1);
        Assert.Equal(1, response.Page);
        Assert.Equal(PaginationConstants.DEFAULT_PAGE_SIZE, response.PageSize);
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

    private static string ToTournamentSlug(DateTimeOffset startsAt) =>
        startsAt.ToUniversalTime().ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
}
