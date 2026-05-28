using Matches.Contracts.Requests;
using Matches.Contracts.Responses;
using Matches.Domain;
using Matches.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Matches.Presentation.Controllers;

[ApiController]
[Route("api/matches")]
public sealed class MatchesController : ControllerBase
{
    private readonly MatchesDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public MatchesController(MatchesDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? tournamentId, CancellationToken cancellationToken)
    {
        IQueryable<Match> query = _dbContext.Matches.AsNoTracking();

        if (tournamentId is not null)
        {
            query = query.Where(match => match.TournamentId == tournamentId);
        }

        MatchResponse[] items = await query
            .OrderBy(match => match.ScheduledAt)
            .Select(match => new MatchResponse(
                match.Id,
                match.TournamentId,
                match.HomeTournamentTeamId,
                match.AwayTournamentTeamId,
                match.ScheduledAt,
                match.Court,
                match.Status.ToString(),
                match.HomeSetsWon,
                match.AwaySetsWon,
                match.WinnerTournamentTeamId))
            .Take(100)
            .ToArrayAsync(cancellationToken);

        return Ok(Envelope<GetMatchesResponse>.Ok(new GetMatchesResponse(items)));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMatchRequest request, CancellationToken cancellationToken)
    {
        CSharpFunctionalExtensions.Result<Match, Error> result = Match.Create(
            request.TournamentId,
            request.HomeTournamentTeamId,
            request.AwayTournamentTeamId,
            request.ScheduledAt,
            request.Court,
            _timeProvider);

        if (result.IsFailure)
        {
            return BadRequest(Envelope.Fail(result.Error));
        }

        await _dbContext.Matches.AddAsync(result.Value, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<MatchResponse>.Ok(ToResponse(result.Value)));
    }

    [HttpPut("{id:guid}/score")]
    public async Task<IActionResult> UpdateScore(Guid id, [FromBody] UpdateMatchScoreRequest request, CancellationToken cancellationToken)
    {
        Match? match = await _dbContext.Matches
            .Include(match => match.Sets)
            .FirstOrDefaultAsync(match => match.Id == id, cancellationToken);

        if (match is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(id)));
        }

        CSharpFunctionalExtensions.UnitResult<Error> result = match.ConfirmScore(
            request.Sets.Select(set => (set.SetNumber, set.HomePoints, set.AwayPoints)),
            _timeProvider);

        if (result.IsFailure)
        {
            return BadRequest(Envelope.Fail(result.Error));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(Envelope<MatchResponse>.Ok(ToResponse(match)));
    }

    private static MatchResponse ToResponse(Match match) =>
        new(
            match.Id,
            match.TournamentId,
            match.HomeTournamentTeamId,
            match.AwayTournamentTeamId,
            match.ScheduledAt,
            match.Court,
            match.Status.ToString(),
            match.HomeSetsWon,
            match.AwaySetsWon,
            match.WinnerTournamentTeamId);
}
