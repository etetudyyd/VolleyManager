using System.Net;
using System.Net.Http.Json;
using Matches.Contracts.Requests;
using Matches.Contracts.Responses;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using VolleyManager.IntegrationTests.Infrastructure;

namespace VolleyManager.IntegrationTests.Matches;

public sealed class MatchFeatureTests : VolleyManagerBaseTests
{
    public MatchFeatureTests(VolleyManagerTestWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreateMatch_WithValidRequest_CreatesMatch()
    {
        await AuthenticateAsAdmin();

        (Guid tournamentId, Guid homeTeamId, Guid awayTeamId) = await CreateMatchTeams();
        CreateMatchRequest request = new(tournamentId, homeTeamId, awayTeamId, DateTimeOffset.UtcNow.AddDays(1), "Court 1");

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/matches", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<MatchResponse> envelope = await ReadEnvelope<MatchResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(homeTeamId, envelope.Result.HomeTournamentTeamId);
        Assert.Equal(awayTeamId, envelope.Result.AwayTournamentTeamId);
        Assert.Equal("Scheduled", envelope.Result.Status);
    }

    [Fact]
    public async Task GetMatches_WithTournamentFilter_ReturnsOnlyTournamentMatches()
    {
        await AuthenticateAsAdmin();

        (Guid targetTournamentId, Guid homeTeamId, Guid awayTeamId) = await CreateMatchTeams();
        (Guid anotherTournamentId, Guid anotherHomeId, Guid anotherAwayId) =
            await CreateMatchTeams("Another Tournament", startsInDays: 14);
        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(targetTournamentId, homeTeamId, awayTeamId, null, "A"));
        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(anotherTournamentId, anotherHomeId, anotherAwayId, null, "B"));

        HttpResponseMessage response = await Client.GetAsync($"/api/matches?tournamentId={targetTournamentId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<PaginationResponse<MatchResponse>> envelope =
            await ReadEnvelope<PaginationResponse<MatchResponse>>(response);

        Assert.NotNull(envelope.Result);
        Assert.Single(envelope.Result.Items);
        Assert.Equal(targetTournamentId, envelope.Result.Items.Single().TournamentId);
        Assert.Equal(1, envelope.Result.TotalCount);
        Assert.Equal(1, envelope.Result.Page);
        Assert.Equal(PaginationConstants.DEFAULT_PAGE_SIZE, envelope.Result.PageSize);
    }

    [Fact]
    public async Task GetMatches_WithTournamentIdsFilter_ReturnsSelectedTournamentMatches()
    {
        await AuthenticateAsAdmin();

        (Guid firstTournamentId, Guid firstHomeId, Guid firstAwayId) =
            await CreateMatchTeams("First Tournament", startsInDays: 7);
        (Guid secondTournamentId, Guid secondHomeId, Guid secondAwayId) =
            await CreateMatchTeams("Second Tournament", startsInDays: 14);
        (Guid thirdTournamentId, Guid thirdHomeId, Guid thirdAwayId) =
            await CreateMatchTeams("Third Tournament", startsInDays: 21);

        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(firstTournamentId, firstHomeId, firstAwayId, null, "A"));
        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(secondTournamentId, secondHomeId, secondAwayId, null, "B"));
        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(thirdTournamentId, thirdHomeId, thirdAwayId, null, "C"));

        HttpResponseMessage response = await Client.GetAsync($"/api/matches?tournamentIds={firstTournamentId},{thirdTournamentId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<PaginationResponse<MatchResponse>> envelope =
            await ReadEnvelope<PaginationResponse<MatchResponse>>(response);

        Assert.NotNull(envelope.Result);
        Assert.Equal(2, envelope.Result.Items.Count);
        Assert.Contains(envelope.Result.Items, match => match.TournamentId == firstTournamentId);
        Assert.Contains(envelope.Result.Items, match => match.TournamentId == thirdTournamentId);
        Assert.DoesNotContain(envelope.Result.Items, match => match.TournamentId == secondTournamentId);
    }

    [Fact]
    public async Task UpdateMatchScore_WithValidScore_CompletesMatch()
    {
        await AuthenticateAsAdmin();

        (Guid tournamentId, Guid homeTeamId, Guid awayTeamId) = await CreateMatchTeams();
        HttpResponseMessage createResponse = await Client.PostAsJsonAsync(
            "/api/matches",
            new CreateMatchRequest(tournamentId, homeTeamId, awayTeamId, null, "A"));
        Envelope<MatchResponse> createdEnvelope = await ReadEnvelope<MatchResponse>(createResponse);
        Assert.NotNull(createdEnvelope.Result);

        UpdateMatchScoreRequest request = new(
        [
            new MatchSetRequest(1, 25, 20),
            new MatchSetRequest(2, 25, 21),
        ]);

        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/matches/{createdEnvelope.Result.Id}/score", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<MatchResponse> envelope = await ReadEnvelope<MatchResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal("Completed", envelope.Result.Status);
        Assert.Equal(2, envelope.Result.HomeSetsWon);
        Assert.Equal(0, envelope.Result.AwaySetsWon);
        Assert.Equal(homeTeamId, envelope.Result.WinnerTournamentTeamId);

        int setCount = await ExecuteInMatchesDb(async dbContext =>
            await dbContext.MatchSets.CountAsync(set => set.MatchId == createdEnvelope.Result.Id));
        Assert.Equal(2, setCount);
    }

    [Fact]
    public async Task UpdateMatchScore_WithMissingMatch_ReturnsNotFound()
    {
        await AuthenticateAsAdmin();

        UpdateMatchScoreRequest request = new([new MatchSetRequest(1, 25, 20)]);

        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/matches/{Guid.CreateVersion7()}/score", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMatch_WithExistingMatch_RemovesMatch()
    {
        await AuthenticateAsAdmin();

        (Guid tournamentId, Guid homeTeamId, Guid awayTeamId) = await CreateMatchTeams();
        HttpResponseMessage createResponse = await Client.PostAsJsonAsync(
            "/api/matches",
            new CreateMatchRequest(tournamentId, homeTeamId, awayTeamId, null, "A"));
        Envelope<MatchResponse> createdEnvelope = await ReadEnvelope<MatchResponse>(createResponse);
        Assert.NotNull(createdEnvelope.Result);

        HttpResponseMessage deleteResponse = await Client.DeleteAsync($"/api/matches/{createdEnvelope.Result.Id}");

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        int matchCount = await ExecuteInMatchesDb(async dbContext =>
            await dbContext.Matches.CountAsync(match => match.Id == createdEnvelope.Result.Id));
        Assert.Equal(0, matchCount);
    }

    [Fact]
    public async Task GenerateMatches_WithValidRequest_CreatesRoundRobinMatches()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid();
        await CreateTournamentTeamValid(tournamentId, "Team A");
        await CreateTournamentTeamValid(tournamentId, "Team B");
        await CreateTournamentTeamValid(tournamentId, "Team C");
        await CreateTournamentTeamValid(tournamentId, "Team D");
        DateTimeOffset startAt = new(2026, 6, 10, 9, 0, 0, TimeSpan.Zero);
        GenerateMatchesRequest request = new(tournamentId, startAt, 2, 50, "Court 1", false, null);

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/matches/generate", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<IReadOnlyList<MatchResponse>> envelope = await ReadEnvelope<IReadOnlyList<MatchResponse>>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(2, envelope.Result.Count);
        Assert.All(envelope.Result, match =>
        {
            Assert.Equal(tournamentId, match.TournamentId);
            Assert.Equal("Scheduled", match.Status);
            Assert.Equal("Court 1", match.Court);
        });
        Assert.Equal(startAt.ToUniversalTime(), envelope.Result[0].ScheduledAt);
        Assert.Equal(startAt.AddMinutes(50).ToUniversalTime(), envelope.Result[^1].ScheduledAt);

        int matchCount = await ExecuteInMatchesDb(async dbContext =>
            await dbContext.Matches.CountAsync(match => match.TournamentId == tournamentId));
        Assert.Equal(2, matchCount);
    }

    [Fact]
    public async Task GenerateMatches_WithPlayoffTemplates_CreatesFutureTemplateMatches()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid();
        await CreateTournamentTeamValid(tournamentId, "Team A");
        await CreateTournamentTeamValid(tournamentId, "Team B");
        await CreateTournamentTeamValid(tournamentId, "Team C");
        await CreateTournamentTeamValid(tournamentId, "Team D");
        DateTimeOffset startAt = new(2026, 6, 10, 9, 0, 0, TimeSpan.Zero);
        GenerateMatchesRequest request = new(tournamentId, startAt, 2, 50, "Court 1", true, 4);

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/matches/generate", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<IReadOnlyList<MatchResponse>> envelope = await ReadEnvelope<IReadOnlyList<MatchResponse>>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(6, envelope.Result.Count);
        Assert.Equal(2, envelope.Result.Count(match => match.Stage == "Group"));
        Assert.Equal(2, envelope.Result.Count(match => match.Stage == "SemiFinal"));
        Assert.Single(envelope.Result, match => match.Stage == "ThirdPlace");
        Assert.Single(envelope.Result, match => match.Stage == "Final");

        MatchResponse templateMatch = envelope.Result.First(match => match.Stage == "SemiFinal");
        Assert.Null(templateMatch.HomeTournamentTeamId);
        Assert.Null(templateMatch.AwayTournamentTeamId);
        Assert.False(string.IsNullOrWhiteSpace(templateMatch.HomePlaceholder));
        Assert.False(string.IsNullOrWhiteSpace(templateMatch.AwayPlaceholder));
    }

    [Fact]
    public async Task GenerateMatches_WhenTournamentHasMatches_ReturnsConflict()
    {
        await AuthenticateAsAdmin();

        (Guid tournamentId, Guid homeTeamId, Guid awayTeamId) = await CreateMatchTeams();
        await Client.PostAsJsonAsync("/api/matches", new CreateMatchRequest(tournamentId, homeTeamId, awayTeamId, null, "A"));
        GenerateMatchesRequest request = new(tournamentId, DateTimeOffset.UtcNow.AddDays(1), 1, null, null);

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/matches/generate", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task<(Guid TournamentId, Guid HomeTeamId, Guid AwayTeamId)> CreateMatchTeams(
        string tournamentTitle = "Tournament",
        int startsInDays = 7)
    {
        Guid tournamentId = await CreateTournamentValid(tournamentTitle, startsInDays);
        Guid homeTeamId = await CreateTournamentTeamValid(tournamentId, $"{tournamentTitle} Home");
        Guid awayTeamId = await CreateTournamentTeamValid(tournamentId, $"{tournamentTitle} Away");
        return (tournamentId, homeTeamId, awayTeamId);
    }
}
