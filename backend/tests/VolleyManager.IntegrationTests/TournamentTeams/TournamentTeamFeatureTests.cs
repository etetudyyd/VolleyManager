using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using TournamentTeams.Contracts.Requests;
using TournamentTeams.Contracts.Responses;
using VolleyManager.IntegrationTests.Infrastructure;

namespace VolleyManager.IntegrationTests.TournamentTeams;

public sealed class TournamentTeamFeatureTests : VolleyManagerBaseTests
{
    public TournamentTeamFeatureTests(VolleyManagerTestWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreateTournamentTeam_WithValidRequest_CreatesTeam()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid();
        Guid captainId = await CreatePlayerValid();
        CreateTournamentTeamRequest request = new(tournamentId, "Avangard", captainId);

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/tournament-teams", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<TournamentTeamResponse> envelope = await ReadEnvelope<TournamentTeamResponse>(response);
        Assert.False(envelope.IsError);
        Assert.NotNull(envelope.Result);
        Assert.Equal("Avangard", envelope.Result.Name);
        Assert.Equal(captainId, envelope.Result.CaptainPlayerId);
    }

    [Fact]
    public async Task GetTournamentTeams_WithTournamentFilter_ReturnsOnlyTournamentTeams()
    {
        Guid targetTournamentId = await CreateTournamentValid("Target Tournament");
        Guid anotherTournamentId = await CreateTournamentValid("Another Tournament", startsInDays: 14);
        await CreateTournamentTeamValid(targetTournamentId, "Target Team");
        await CreateTournamentTeamValid(anotherTournamentId, "Another Team");

        HttpResponseMessage response = await Client.GetAsync($"/api/tournament-teams?tournamentId={targetTournamentId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<PaginationResponse<TournamentTeamResponse>> envelope =
            await ReadEnvelope<PaginationResponse<TournamentTeamResponse>>(response);

        Assert.NotNull(envelope.Result);
        Assert.Single(envelope.Result.Items);
        Assert.Equal("Target Team", envelope.Result.Items.Single().Name);
        Assert.Equal(1, envelope.Result.TotalCount);
        Assert.Equal(1, envelope.Result.Page);
        Assert.Equal(PaginationConstants.DEFAULT_PAGE_SIZE, envelope.Result.PageSize);
    }

    [Fact]
    public async Task AddPlayer_WithExistingTeam_CreatesRosterEntry()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid();
        Guid playerId = await CreatePlayerValid();
        Guid teamId = await CreateTournamentTeamValid(tournamentId);
        AddTournamentTeamPlayerRequest request = new(playerId, true);

        HttpResponseMessage response = await Client.PostAsJsonAsync($"/api/tournament-teams/{teamId}/players", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Envelope<TournamentTeamPlayerResponse> envelope = await ReadEnvelope<TournamentTeamPlayerResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(playerId, envelope.Result.PlayerId);
        Assert.True(envelope.Result.IsCaptain);

        bool exists = await ExecuteInTournamentTeamsDb(async dbContext =>
            await dbContext.TournamentTeamPlayers.AnyAsync(player => player.PlayerId == playerId));
        Assert.True(exists);
    }

    [Fact]
    public async Task AddPlayer_ToWomenTournamentWithMalePlayer_ReturnsBadRequest()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid(tournamentType: "WOMEN");
        Guid playerId = await CreatePlayerValid(gender: "Male");
        Guid teamId = await CreateTournamentTeamValid(tournamentId);
        AddTournamentTeamPlayerRequest request = new(playerId, false);

        HttpResponseMessage response = await Client.PostAsJsonAsync($"/api/tournament-teams/{teamId}/players", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddPlayer_ToMixedTournamentAllowsMalePlayerAndReturnsWarning()
    {
        await AuthenticateAsAdmin();

        Guid tournamentId = await CreateTournamentValid(tournamentType: "MIX");
        Guid malePlayerId = await CreatePlayerValid(gender: "Male");
        Guid femalePlayerId = await CreatePlayerValid("Olena", "Shevchenko", "Female");
        Guid teamId = await CreateTournamentTeamValid(tournamentId);

        HttpResponseMessage maleFirstResponse = await Client.PostAsJsonAsync(
            $"/api/tournament-teams/{teamId}/players",
            new AddTournamentTeamPlayerRequest(malePlayerId, false));

        Assert.Equal(HttpStatusCode.OK, maleFirstResponse.StatusCode);

        HttpResponseMessage warningResponse = await Client.GetAsync($"/api/tournament-teams/tournaments/{tournamentId}/rosters");
        Assert.Equal(HttpStatusCode.OK, warningResponse.StatusCode);
        Envelope<IReadOnlyList<TournamentTeamRosterResponse>> warningEnvelope =
            await ReadEnvelope<IReadOnlyList<TournamentTeamRosterResponse>>(warningResponse);
        Assert.NotNull(warningEnvelope.Result);
        Assert.True(warningEnvelope.Result.Single().MissingFemalePlayer);

        HttpResponseMessage femaleResponse = await Client.PostAsJsonAsync(
            $"/api/tournament-teams/{teamId}/players",
            new AddTournamentTeamPlayerRequest(femalePlayerId, false));

        Assert.Equal(HttpStatusCode.OK, femaleResponse.StatusCode);

        HttpResponseMessage completeRosterResponse = await Client.GetAsync($"/api/tournament-teams/tournaments/{tournamentId}/rosters");
        Assert.Equal(HttpStatusCode.OK, completeRosterResponse.StatusCode);
        Envelope<IReadOnlyList<TournamentTeamRosterResponse>> completeRosterEnvelope =
            await ReadEnvelope<IReadOnlyList<TournamentTeamRosterResponse>>(completeRosterResponse);
        Assert.NotNull(completeRosterEnvelope.Result);
        Assert.False(completeRosterEnvelope.Result.Single().MissingFemalePlayer);
    }

    [Fact]
    public async Task AddPlayer_WithMissingTeam_ReturnsNotFound()
    {
        await AuthenticateAsAdmin();

        AddTournamentTeamPlayerRequest request = new(Guid.CreateVersion7(), false);

        HttpResponseMessage response = await Client.PostAsJsonAsync($"/api/tournament-teams/{Guid.CreateVersion7()}/players", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
