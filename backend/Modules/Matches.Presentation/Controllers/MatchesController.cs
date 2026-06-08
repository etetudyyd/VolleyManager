using Auth.Contracts;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using Matches.Application.Features.GenerateMatches;
using Matches.Contracts.Requests;
using Matches.Contracts.Responses;
using Matches.Domain;
using Matches.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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

    public MatchesController(
        MatchesDbContext dbContext,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetMatchesRequest request,
        CancellationToken cancellationToken)
    {
        int normalizedPage = Math.Max(1, request.Page ?? PaginationConstants.DEFAULT_PAGE);
        int normalizedPageSize = NormalizePageSize(request.PageSize);
        IQueryable<Match> query = _dbContext.Matches
            .AsNoTracking()
            .Include(match => match.Sets);

        if (request.TournamentId is not null)
        {
            query = query.Where(match => match.TournamentId == request.TournamentId);
        }
        else
        {
            Guid[] tournamentIds = ParseTournamentIds(request.TournamentIds);
            if (tournamentIds.Length > 0)
            {
                query = query.Where(match => tournamentIds.Contains(match.TournamentId));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Status)
            && Enum.TryParse(request.Status.Trim(), ignoreCase: true, out MatchStatus status))
        {
            query = query.Where(match => match.Status == status);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        query = ApplySorting(query, request.SortBy, request.SortDirection);

        List<MatchResponse> items = await query
            .Select(match => new MatchResponse(
                match.Id,
                match.TournamentId,
                match.HomeTournamentTeamId,
                match.AwayTournamentTeamId,
                match.ScheduledAt,
                match.Court,
                match.Stage.ToString(),
                match.RoundNumber,
                match.BracketPosition,
                match.HomePlaceholder,
                match.AwayPlaceholder,
                match.Status.ToString(),
                match.HomeSetsWon,
                match.AwaySetsWon,
                match.WinnerTournamentTeamId,
                match.Sets
                    .OrderBy(set => set.SetNumber)
                    .Select(set => new MatchSetResponse(
                        set.Id,
                        set.MatchId,
                        set.SetNumber,
                        set.HomePoints,
                        set.AwayPoints))
                    .ToArray()))
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        PaginationResponse<MatchResponse> response = new(
            items,
            totalCount,
            normalizedPage,
            normalizedPageSize);

        return Ok(Envelope<PaginationResponse<MatchResponse>>.Ok(response));
    }

    [HttpPost]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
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

    [HttpPost("generate")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> Generate(
        [FromBody] GenerateMatchesRequest request,
        [FromServices] ICommandHandler<IReadOnlyList<MatchResponse>, GenerateMatchesCommand> handler,
        CancellationToken cancellationToken)
    {
        GenerateMatchesCommand command = GenerateMatchesCommandMapper.FromRequest(request);
        Result<IReadOnlyList<MatchResponse>, Error> result = await handler.Handle(command, cancellationToken);

        return ToActionResult(result);
    }

    [HttpPut("{id:guid}/score")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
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

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMatchRequest request, CancellationToken cancellationToken)
    {
        Match? match = await _dbContext.Matches
            .Include(match => match.Sets)
            .FirstOrDefaultAsync(match => match.Id == id, cancellationToken);

        if (match is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(id)));
        }

        UnitResult<Error> teamsResult = match.SetTeams(
            request.HomeTournamentTeamId,
            request.AwayTournamentTeamId,
            _timeProvider);
        if (teamsResult.IsFailure)
        {
            return Error(teamsResult.Error);
        }

        match.SetSchedule(request.ScheduledAt, request.Court, _timeProvider);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(Envelope<MatchResponse>.Ok(ToResponse(match)));
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateMatchStatusRequest request, CancellationToken cancellationToken)
    {
        Match? match = await _dbContext.Matches
            .Include(match => match.Sets)
            .FirstOrDefaultAsync(match => match.Id == id, cancellationToken);

        if (match is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(id)));
        }

        if (!Enum.TryParse(request.Status, ignoreCase: true, out MatchStatus status))
        {
            return Error(SharedKernel.Error.Validation("match.status.invalid", "Match status is invalid.", "status"));
        }

        UnitResult<Error> result = match.SetStatus(status, _timeProvider);
        if (result.IsFailure)
        {
            return Error(result.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(Envelope<MatchResponse>.Ok(ToResponse(match)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Match? match = await _dbContext.Matches
            .Include(match => match.Sets)
            .FirstOrDefaultAsync(match => match.Id == id, cancellationToken);

        if (match is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(id)));
        }

        _dbContext.Matches.Remove(match);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<object>.Ok(new { id }));
    }

    [HttpPut("rotate")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> RotateGames([FromBody] RotateGamesRequest request, CancellationToken cancellationToken)
    {
        if (request.FirstMatchId == request.SecondMatchId)
        {
            return Error(SharedKernel.Error.Validation("matches.rotate.same", "Select two different matches.", "secondMatchId"));
        }

        List<Match> matches = await _dbContext.Matches
            .Include(match => match.Sets)
            .Where(match => match.Id == request.FirstMatchId || match.Id == request.SecondMatchId)
            .ToListAsync(cancellationToken);

        Match? first = matches.FirstOrDefault(match => match.Id == request.FirstMatchId);
        Match? second = matches.FirstOrDefault(match => match.Id == request.SecondMatchId);

        if (first is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(request.FirstMatchId)));
        }

        if (second is null)
        {
            return NotFound(Envelope.Fail(MatchErrors.NotFound(request.SecondMatchId)));
        }

        first.SwapScheduleWith(second, _timeProvider);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<IReadOnlyList<MatchResponse>>.Ok([ToResponse(first), ToResponse(second)]));
    }

    [HttpPost("sync-statuses")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> SyncStatuses(CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        List<Match> matches = await _dbContext.Matches
            .Where(match => match.Status == MatchStatus.Scheduled && match.ScheduledAt <= now)
            .ToListAsync(cancellationToken);

        int changed = 0;
        foreach (Match match in matches)
        {
            if (match.ApplyDateStatus(now, _timeProvider))
            {
                changed++;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<object>.Ok(new { changed }));
    }

    private static MatchResponse ToResponse(Match match) =>
        new(
            match.Id,
            match.TournamentId,
            match.HomeTournamentTeamId,
            match.AwayTournamentTeamId,
            match.ScheduledAt,
            match.Court,
            match.Stage.ToString(),
            match.RoundNumber,
            match.BracketPosition,
            match.HomePlaceholder,
            match.AwayPlaceholder,
            match.Status.ToString(),
            match.HomeSetsWon,
            match.AwaySetsWon,
            match.WinnerTournamentTeamId,
            match.Sets
                .OrderBy(set => set.SetNumber)
                .Select(set => new MatchSetResponse(
                    set.Id,
                    set.MatchId,
                    set.SetNumber,
                    set.HomePoints,
                    set.AwayPoints))
                .ToArray());

    private IActionResult ToActionResult<TValue>(Result<TValue, Error> result)
    {
        return result.IsSuccess
            ? Ok(Envelope<TValue>.Ok(result.Value))
            : Error(result.Error);
    }

    private ObjectResult Error(Error error)
    {
        int statusCode = error.Type switch
        {
            ErrorType.VALIDATION => StatusCodes.Status400BadRequest,
            ErrorType.NOT_FOUND => StatusCodes.Status404NotFound,
            ErrorType.CONFLICT => StatusCodes.Status409Conflict,
            ErrorType.AUTHENTICATION => StatusCodes.Status401Unauthorized,
            ErrorType.AUTHORIZATION => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };

        return StatusCode(statusCode, Envelope.Fail(error));
    }

    private static IQueryable<Match> ApplySorting(
        IQueryable<Match> query,
        string sortBy,
        string sortDirection)
    {
        bool isDescending = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "court" => isDescending
                ? query.OrderByDescending(match => match.Court)
                : query.OrderBy(match => match.Court),
            "status" => isDescending
                ? query.OrderByDescending(match => match.Status)
                : query.OrderBy(match => match.Status),
            _ => isDescending
                ? query.OrderByDescending(match => match.ScheduledAt)
                : query.OrderBy(match => match.ScheduledAt),
        };
    }

    private static int NormalizePageSize(int? pageSize)
    {
        int value = pageSize ?? PaginationConstants.DEFAULT_PAGE_SIZE;
        return value <= 0 ? PaginationConstants.DEFAULT_PAGE_SIZE : Math.Min(value, PaginationConstants.MAX_PAGE_SIZE);
    }

    private static Guid[] ParseTournamentIds(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => Guid.TryParse(id, out Guid tournamentId) ? tournamentId : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();
    }
}
