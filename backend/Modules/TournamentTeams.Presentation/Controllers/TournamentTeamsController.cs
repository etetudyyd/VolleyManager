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
    public async Task<IActionResult> GetAll(
        [FromQuery] GetTournamentTeamsRequest request,
        CancellationToken cancellationToken)
    {
        int normalizedPage = Math.Max(1, request.Page ?? PaginationConstants.DEFAULT_PAGE);
        int normalizedPageSize = NormalizePageSize(request.PageSize);
        IQueryable<TournamentTeam> query = _dbContext.TournamentTeams.AsNoTracking();

        if (request.TournamentId is not null)
        {
            query = query.Where(team => team.TournamentId == request.TournamentId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(team => EF.Functions.ILike(team.Name, $"%{request.Search}%"));
        }

        if (!string.IsNullOrWhiteSpace(request.Status)
            && Enum.TryParse(request.Status.Trim(), ignoreCase: true, out TournamentTeamStatus status))
        {
            query = query.Where(team => team.Status == status);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        query = ApplySorting(query, request.SortBy, request.SortDirection);

        List<TournamentTeamResponse> items = await query
            .Select(team => new TournamentTeamResponse(team.Id, team.TournamentId, team.Name, team.CaptainPlayerId, team.Status.ToString()))
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        PaginationResponse<TournamentTeamResponse> response = new(
            items,
            totalCount,
            normalizedPage,
            normalizedPageSize);

        return Ok(Envelope<PaginationResponse<TournamentTeamResponse>>.Ok(response));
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

    private static IQueryable<TournamentTeam> ApplySorting(
        IQueryable<TournamentTeam> query,
        string sortBy,
        string sortDirection)
    {
        bool isDescending = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "status" => isDescending
                ? query.OrderByDescending(team => team.Status)
                : query.OrderBy(team => team.Status),
            _ => isDescending
                ? query.OrderByDescending(team => team.Name)
                : query.OrderBy(team => team.Name),
        };
    }

    private static int NormalizePageSize(int? pageSize)
    {
        int value = pageSize ?? PaginationConstants.DEFAULT_PAGE_SIZE;
        return value <= 0 ? PaginationConstants.DEFAULT_PAGE_SIZE : Math.Min(value, PaginationConstants.MAX_PAGE_SIZE);
    }
}
