using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using TournamentTeams.Contracts.Requests;
using TournamentTeams.Contracts.Responses;
using TournamentTeams.Domain;
using TournamentTeams.Infrastructure.Persistence;

namespace TournamentTeams.Presentation.Controllers;

[ApiController]
[Route("api/tournament-teams")]
public sealed class TournamentTeamsController : ControllerBase
{
    private readonly TournamentTeamsDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public TournamentTeamsController(TournamentTeamsDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? tournamentId, CancellationToken cancellationToken)
    {
        IQueryable<TournamentTeam> query = _dbContext.TournamentTeams.AsNoTracking();

        if (tournamentId is not null)
        {
            query = query.Where(team => team.TournamentId == tournamentId);
        }

        TournamentTeamResponse[] items = await query
            .OrderBy(team => team.Name)
            .Select(team => new TournamentTeamResponse(team.Id, team.TournamentId, team.Name, team.CaptainPlayerId, team.Status.ToString()))
            .Take(100)
            .ToArrayAsync(cancellationToken);

        return Ok(Envelope<GetTournamentTeamsResponse>.Ok(new GetTournamentTeamsResponse(items)));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTournamentTeamRequest request, CancellationToken cancellationToken)
    {
        CSharpFunctionalExtensions.Result<TournamentTeam, Error> result =
            TournamentTeam.Create(request.TournamentId, request.Name, request.CaptainPlayerId, _timeProvider);

        if (result.IsFailure)
        {
            return BadRequest(Envelope.Fail(result.Error));
        }

        await _dbContext.TournamentTeams.AddAsync(result.Value, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        TournamentTeam team = result.Value;
        return Ok(Envelope<TournamentTeamResponse>.Ok(new TournamentTeamResponse(team.Id, team.TournamentId, team.Name, team.CaptainPlayerId, team.Status.ToString())));
    }

    [HttpPost("{teamId:guid}/players")]
    public async Task<IActionResult> AddPlayer(Guid teamId, [FromBody] AddTournamentTeamPlayerRequest request, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        CSharpFunctionalExtensions.Result<TournamentTeamPlayer, Error> result =
            TournamentTeamPlayer.Create(team.TournamentId, team.Id, request.PlayerId, request.IsCaptain, _timeProvider);

        if (result.IsFailure)
        {
            return BadRequest(Envelope.Fail(result.Error));
        }

        await _dbContext.TournamentTeamPlayers.AddAsync(result.Value, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        TournamentTeamPlayer player = result.Value;
        return Ok(Envelope<TournamentTeamPlayerResponse>.Ok(new TournamentTeamPlayerResponse(player.Id, player.TournamentId, player.TournamentTeamId, player.PlayerId, player.IsCaptain)));
    }
}
