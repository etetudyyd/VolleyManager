using System.Security.Claims;
using Auth.Contracts;
using Matches.Domain;
using Matches.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Players.Infrastructure.Persistence;
using SharedKernel;
using TournamentTeams.Contracts.Requests;
using TournamentTeams.Contracts.Responses;
using TournamentTeams.Domain;
using TournamentTeams.Infrastructure.Persistence;
using Tournaments.Domain.VOs;
using Tournaments.Infrastructure.Persistence;

namespace TournamentTeams.Presentation.Controllers;

[ApiController]
[Route("api/tournament-teams")]
public sealed class TournamentTeamsController : ControllerBase
{
    private readonly TournamentTeamsDbContext _dbContext;
    private readonly MatchesDbContext _matchesDbContext;
    private readonly PlayersDbContext _playersDbContext;
    private readonly TournamentsDbContext _tournamentsDbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IdentityOptions _identityOptions;

    public TournamentTeamsController(
        TournamentTeamsDbContext dbContext,
        MatchesDbContext matchesDbContext,
        PlayersDbContext playersDbContext,
        TournamentsDbContext tournamentsDbContext,
        TimeProvider timeProvider,
        IOptions<IdentityOptions> identityOptions)
    {
        _dbContext = dbContext;
        _matchesDbContext = matchesDbContext;
        _playersDbContext = playersDbContext;
        _tournamentsDbContext = tournamentsDbContext;
        _timeProvider = timeProvider;
        _identityOptions = identityOptions.Value;
    }

    [HttpGet("players/{playerId:guid}/tournaments")]
    public async Task<IActionResult> GetPlayerTournaments(Guid playerId, CancellationToken cancellationToken)
    {
        bool playerExists = await _playersDbContext.Players
            .AsNoTracking()
            .AnyAsync(player => player.Id == playerId, cancellationToken);
        if (!playerExists)
        {
            return NotFound(Envelope.Fail(Players.Domain.PlayerErrors.NotFound(playerId)));
        }

        var playerTeams = await _dbContext.TournamentTeamPlayers
            .AsNoTracking()
            .Where(player => player.PlayerId == playerId)
            .Join(
                _dbContext.TournamentTeams.AsNoTracking(),
                player => player.TournamentTeamId,
                team => team.Id,
                (player, team) => new
                {
                    player.TournamentId,
                    TeamId = team.Id,
                    TeamName = team.Name,
                })
            .ToListAsync(cancellationToken);

        Guid[] tournamentIds = playerTeams
            .Select(team => team.TournamentId)
            .Distinct()
            .ToArray();
        Guid[] teamIds = playerTeams
            .Select(team => team.TeamId)
            .Distinct()
            .ToArray();

        if (tournamentIds.Length == 0 || teamIds.Length == 0)
        {
            return Ok(Envelope<IReadOnlyList<PlayerTournamentResponse>>.Ok([]));
        }

        Dictionary<Guid, int> completedMatchesByTeam = await _matchesDbContext.Matches
            .AsNoTracking()
            .Where(match =>
                match.Status == MatchStatus.Completed
                && ((match.HomeTournamentTeamId.HasValue && teamIds.Contains(match.HomeTournamentTeamId.Value))
                    || (match.AwayTournamentTeamId.HasValue && teamIds.Contains(match.AwayTournamentTeamId.Value))))
            .GroupBy(match => match.HomeTournamentTeamId.HasValue && teamIds.Contains(match.HomeTournamentTeamId.Value)
                ? match.HomeTournamentTeamId!.Value
                : match.AwayTournamentTeamId!.Value)
            .Select(group => new { TeamId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.TeamId, row => row.Count, cancellationToken);

        var tournaments = await _tournamentsDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournamentIds.Contains(tournament.Id))
            .Select(tournament => new
            {
                tournament.Id,
                Slug = tournament.Slug.Value,
                Title = tournament.Title.Value,
                Status = tournament.Status.ToString(),
                tournament.StartsAt,
                tournament.EndsAt,
            })
            .ToDictionaryAsync(tournament => tournament.Id, cancellationToken);

        List<PlayerTournamentResponse> response = playerTeams
            .Select(team => new
            {
                Team = team,
                CompletedMatchesCount = completedMatchesByTeam.GetValueOrDefault(team.TeamId),
            })
            .Where(row => row.CompletedMatchesCount > 0 && tournaments.ContainsKey(row.Team.TournamentId))
            .Select(row =>
            {
                var tournament = tournaments[row.Team.TournamentId];
                return new PlayerTournamentResponse(
                    tournament.Id,
                    tournament.Slug,
                    tournament.Title,
                    tournament.Status,
                    tournament.StartsAt,
                    tournament.EndsAt,
                    row.Team.TeamId,
                    row.Team.TeamName,
                    row.CompletedMatchesCount);
            })
            .OrderByDescending(tournament => tournament.EndsAt)
            .ThenBy(tournament => tournament.Title)
            .ToList();

        return Ok(Envelope<IReadOnlyList<PlayerTournamentResponse>>.Ok(response));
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
            .Select(team => new TournamentTeamResponse(
                team.Id,
                team.TournamentId,
                team.Name,
                team.CaptainPlayerId,
                team.Status.ToString(),
                team.PaymentStatus.ToString(),
                _dbContext.TournamentTeamPlayers.Count(player => player.TournamentTeamId == team.Id)))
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

    [HttpGet("tournaments/{tournamentId:guid}/rosters")]
    public async Task<IActionResult> GetTournamentRosters(Guid tournamentId, CancellationToken cancellationToken)
    {
        string? tournamentType = await _tournamentsDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == tournamentId)
            .Select(tournament => tournament.TournamentType.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (tournamentType is null)
        {
            return NotFound(Envelope.Fail(SharedKernel.Error.NotFound("tournament.notFound", $"Tournament '{tournamentId}' was not found.", "tournamentId")));
        }

        var teams = await _dbContext.TournamentTeams
            .AsNoTracking()
            .Where(team => team.TournamentId == tournamentId)
            .OrderBy(team => team.Name)
            .ToListAsync(cancellationToken);

        Guid[] playerIds = await _dbContext.TournamentTeamPlayers
            .AsNoTracking()
            .Where(player => player.TournamentId == tournamentId)
            .Select(player => player.PlayerId)
            .ToArrayAsync(cancellationToken);

        Dictionary<Guid, Players.Domain.Player> players = await _playersDbContext.Players
            .AsNoTracking()
            .Where(player => playerIds.Contains(player.Id))
            .ToDictionaryAsync(player => player.Id, cancellationToken);

        List<TournamentTeamRosterResponse> response = [];
        foreach (TournamentTeam team in teams)
        {
            var rosterRows = await _dbContext.TournamentTeamPlayers
                .AsNoTracking()
                .Where(player => player.TournamentTeamId == team.Id)
                .OrderByDescending(player => player.IsCaptain)
                .ThenBy(player => player.CreatedAt)
                .Select(player => new { player.PlayerId, player.IsCaptain, player.TournamentPosition })
                .ToListAsync(cancellationToken);

            List<TournamentTeamRosterPlayerResponse> rosterPlayers = rosterRows
                .Where(player => players.ContainsKey(player.PlayerId))
                .Select(player => new TournamentTeamRosterPlayerResponse(
                    player.PlayerId,
                    players[player.PlayerId].FirstName,
                    players[player.PlayerId].LastName,
                    player.IsCaptain,
                    player.TournamentPosition))
                .ToList();
            bool missingFemalePlayer = string.Equals(tournamentType, nameof(TournamentTypes.MIX), StringComparison.Ordinal)
                && rosterPlayers.Count > 0
                && !rosterRows
                    .Where(player => players.ContainsKey(player.PlayerId))
                    .Any(player => players[player.PlayerId].Gender == Players.Domain.PlayerGender.Female);

            response.Add(new TournamentTeamRosterResponse(
                team.Id,
                team.TournamentId,
                team.Name,
                team.CaptainPlayerId,
                team.Status.ToString(),
                team.PaymentStatus.ToString(),
                missingFemalePlayer,
                rosterPlayers));
        }

        return Ok(Envelope<IReadOnlyList<TournamentTeamRosterResponse>>.Ok(response));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTournamentTeamRequest request, CancellationToken cancellationToken)
    {
        bool isAdmin = IsAdmin();
        Guid? captainPlayerId = request.CaptainPlayerId;

        if (!isAdmin)
        {
            CSharpFunctionalExtensions.Result<Players.Domain.Player, Error> currentPlayerResult = await GetCurrentPlayer(cancellationToken);
            if (currentPlayerResult.IsFailure)
            {
                return Error(currentPlayerResult.Error);
            }

            captainPlayerId = currentPlayerResult.Value.Id;

            Error? deadlineError = await GetDeadlineError(request.TournamentId, isAdmin, cancellationToken);
            if (deadlineError is not null)
            {
                return Error(deadlineError);
            }

            bool alreadyInTeam = await _dbContext.TournamentTeamPlayers
                .AnyAsync(player => player.TournamentId == request.TournamentId && player.PlayerId == captainPlayerId, cancellationToken);
            if (alreadyInTeam)
            {
                return Error(TournamentTeamErrors.PlayerAlreadyInTournamentTeam);
            }

            Error? genderError = await GetRosterGenderError(request.TournamentId, teamId: null, captainPlayerId.Value, cancellationToken);
            if (genderError is not null)
            {
                return Error(genderError);
            }
        }

        CSharpFunctionalExtensions.Result<TournamentTeam, Error> result =
            TournamentTeam.Create(request.TournamentId, request.Name, captainPlayerId, _timeProvider);

        if (result.IsFailure)
        {
            return BadRequest(Envelope.Fail(result.Error));
        }

        if (captainPlayerId is not null && isAdmin)
        {
            Error? genderError = await GetRosterGenderError(result.Value.TournamentId, teamId: null, captainPlayerId.Value, cancellationToken);
            if (genderError is not null)
            {
                return Error(genderError);
            }
        }

        await _dbContext.TournamentTeams.AddAsync(result.Value, cancellationToken);
        if (captainPlayerId is not null)
        {
            CSharpFunctionalExtensions.Result<TournamentTeamPlayer, Error> playerResult =
                TournamentTeamPlayer.Create(result.Value.TournamentId, result.Value.Id, captainPlayerId.Value, isCaptain: true, _timeProvider);
            if (playerResult.IsFailure)
            {
                return Error(playerResult.Error);
            }

            await _dbContext.TournamentTeamPlayers.AddAsync(playerResult.Value, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        TournamentTeam team = result.Value;
        return Ok(Envelope<TournamentTeamResponse>.Ok(ToResponse(team, captainPlayerId is null ? 0 : 1)));
    }

    [Authorize]
    [HttpPut("{teamId:guid}")]
    public async Task<IActionResult> Update(Guid teamId, [FromBody] UpdateTournamentTeamRequest request, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        Error? deadlineError = await GetDeadlineError(team.TournamentId, IsAdmin(), cancellationToken);
        if (deadlineError is not null)
        {
            return Error(deadlineError);
        }

        CSharpFunctionalExtensions.UnitResult<Error> renameResult = team.Rename(request.Name, _timeProvider);
        if (renameResult.IsFailure)
        {
            return Error(renameResult.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        int playersCount = await _dbContext.TournamentTeamPlayers.CountAsync(player => player.TournamentTeamId == team.Id, cancellationToken);

        return Ok(Envelope<TournamentTeamResponse>.Ok(ToResponse(team, playersCount)));
    }

    [Authorize(Roles = AuthRoleNames.ADMIN)]
    [HttpPut("{teamId:guid}/payment-status")]
    public async Task<IActionResult> UpdatePaymentStatus(
        Guid teamId,
        [FromBody] UpdateTournamentTeamPaymentStatusRequest request,
        CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        CSharpFunctionalExtensions.UnitResult<Error> result = team.SetPaymentStatus(request.PaymentStatus, _timeProvider);
        if (result.IsFailure)
        {
            return Error(result.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        int playersCount = await _dbContext.TournamentTeamPlayers.CountAsync(player => player.TournamentTeamId == team.Id, cancellationToken);

        return Ok(Envelope<TournamentTeamResponse>.Ok(ToResponse(team, playersCount)));
    }

    [Authorize]
    [HttpPost("{teamId:guid}/players")]
    public async Task<IActionResult> AddPlayer(Guid teamId, [FromBody] AddTournamentTeamPlayerRequest request, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        Error? deadlineError = await GetDeadlineError(team.TournamentId, IsAdmin(), cancellationToken);
        if (deadlineError is not null)
        {
            return Error(deadlineError);
        }

        Error? genderError = await GetRosterGenderError(team.TournamentId, team.Id, request.PlayerId, cancellationToken);
        if (genderError is not null)
        {
            return Error(genderError);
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
        return Ok(Envelope<TournamentTeamPlayerResponse>.Ok(new TournamentTeamPlayerResponse(player.Id, player.TournamentId, player.TournamentTeamId, player.PlayerId, player.IsCaptain, player.TournamentPosition)));
    }

    [Authorize(Roles = AuthRoleNames.ADMIN)]
    [HttpDelete("{teamId:guid}")]
    public async Task<IActionResult> Delete(Guid teamId, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        List<TournamentTeamPlayer> players = await _dbContext.TournamentTeamPlayers
            .Where(player => player.TournamentTeamId == teamId)
            .ToListAsync(cancellationToken);
        List<TournamentTeamJoinRequest> joinRequests = await _dbContext.TournamentTeamJoinRequests
            .Where(request => request.TournamentTeamId == teamId)
            .ToListAsync(cancellationToken);

        _dbContext.TournamentTeamPlayers.RemoveRange(players);
        _dbContext.TournamentTeamJoinRequests.RemoveRange(joinRequests);
        _dbContext.TournamentTeams.Remove(team);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [Authorize]
    [HttpDelete("{teamId:guid}/players/{playerId:guid}")]
    public async Task<IActionResult> RemovePlayer(Guid teamId, Guid playerId, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        TournamentTeamPlayer? teamPlayer = await _dbContext.TournamentTeamPlayers
            .FirstOrDefaultAsync(player => player.TournamentTeamId == teamId && player.PlayerId == playerId, cancellationToken);
        if (teamPlayer is null)
        {
            return NotFound(Envelope.Fail(SharedKernel.Error.NotFound("tournamentTeamPlayer.notFound", "Team player was not found.", "playerId")));
        }

        _dbContext.TournamentTeamPlayers.Remove(teamPlayer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [Authorize]
    [HttpPut("{teamId:guid}/players/{playerId:guid}/position")]
    public async Task<IActionResult> UpdatePlayerPosition(
        Guid teamId,
        Guid playerId,
        [FromBody] UpdateTournamentTeamPlayerPositionRequest request,
        CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        TournamentTeamPlayer? teamPlayer = await _dbContext.TournamentTeamPlayers
            .FirstOrDefaultAsync(player => player.TournamentTeamId == teamId && player.PlayerId == playerId, cancellationToken);
        if (teamPlayer is null)
        {
            return NotFound(Envelope.Fail(SharedKernel.Error.NotFound("tournamentTeamPlayer.notFound", "Team player was not found.", "playerId")));
        }

        CSharpFunctionalExtensions.UnitResult<Error> result = teamPlayer.SetTournamentPosition(request.Position);
        if (result.IsFailure)
        {
            return Error(result.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<TournamentTeamPlayerResponse>.Ok(new TournamentTeamPlayerResponse(
            teamPlayer.Id,
            teamPlayer.TournamentId,
            teamPlayer.TournamentTeamId,
            teamPlayer.PlayerId,
            teamPlayer.IsCaptain,
            teamPlayer.TournamentPosition)));
    }

    [Authorize]
    [HttpPost("{teamId:guid}/join-requests")]
    public async Task<IActionResult> RequestToJoin(Guid teamId, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        Error? deadlineError = await GetDeadlineError(team.TournamentId, IsAdmin(), cancellationToken);
        if (deadlineError is not null)
        {
            return Error(deadlineError);
        }

        CSharpFunctionalExtensions.Result<Players.Domain.Player, Error> currentPlayerResult = await GetCurrentPlayer(cancellationToken);
        if (currentPlayerResult.IsFailure)
        {
            return Error(currentPlayerResult.Error);
        }

        Players.Domain.Player currentPlayer = currentPlayerResult.Value;
        bool alreadyInTeam = await _dbContext.TournamentTeamPlayers
            .AnyAsync(player => player.TournamentId == team.TournamentId && player.PlayerId == currentPlayer.Id, cancellationToken);
        if (alreadyInTeam)
        {
            return Error(TournamentTeamErrors.PlayerAlreadyInTournamentTeam);
        }

        Error? genderError = await GetRosterGenderError(team.TournamentId, team.Id, currentPlayer.Id, cancellationToken);
        if (genderError is not null)
        {
            return Error(genderError);
        }

        bool alreadyPending = await _dbContext.TournamentTeamJoinRequests
            .AnyAsync(request =>
                request.TournamentTeamId == team.Id
                && request.PlayerId == currentPlayer.Id
                && request.Status == TournamentTeamJoinRequestStatus.Pending,
                cancellationToken);
        if (alreadyPending)
        {
            return Error(TournamentTeamJoinRequestErrors.AlreadyPending);
        }

        CSharpFunctionalExtensions.Result<TournamentTeamJoinRequest, Error> requestResult =
            TournamentTeamJoinRequest.Create(team.TournamentId, team.Id, currentPlayer.Id, _timeProvider);
        if (requestResult.IsFailure)
        {
            return Error(requestResult.Error);
        }

        await _dbContext.TournamentTeamJoinRequests.AddAsync(requestResult.Value, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<TournamentTeamJoinRequestResponse>.Ok(ToResponse(requestResult.Value)));
    }

    [Authorize]
    [HttpGet("{teamId:guid}/join-requests")]
    public async Task<IActionResult> GetJoinRequests(Guid teamId, CancellationToken cancellationToken)
    {
        TournamentTeam? team = await _dbContext.TournamentTeams.FirstOrDefaultAsync(team => team.Id == teamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(teamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        List<TournamentTeamJoinRequest> requests = await _dbContext.TournamentTeamJoinRequests
            .AsNoTracking()
            .Where(request => request.TournamentTeamId == teamId)
            .OrderByDescending(request => request.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(Envelope<IReadOnlyList<TournamentTeamJoinRequestResponse>>.Ok(requests.Select(ToResponse).ToList()));
    }

    [Authorize]
    [HttpPost("join-requests/{requestId:guid}/approve")]
    public async Task<IActionResult> ApproveJoinRequest(Guid requestId, CancellationToken cancellationToken)
    {
        return await ProcessJoinRequest(requestId, approve: true, cancellationToken);
    }

    [Authorize]
    [HttpPost("join-requests/{requestId:guid}/reject")]
    public async Task<IActionResult> RejectJoinRequest(Guid requestId, CancellationToken cancellationToken)
    {
        return await ProcessJoinRequest(requestId, approve: false, cancellationToken);
    }

    [Authorize]
    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(CancellationToken cancellationToken)
    {
        CSharpFunctionalExtensions.Result<Players.Domain.Player, Error> currentPlayerResult = await GetCurrentPlayer(cancellationToken);
        if (currentPlayerResult.IsFailure)
        {
            return Error(currentPlayerResult.Error);
        }

        Guid currentPlayerId = currentPlayerResult.Value.Id;

        Guid[] captainTeamIds = await _dbContext.TournamentTeams
            .AsNoTracking()
            .Where(team => team.CaptainPlayerId == currentPlayerId)
            .Select(team => team.Id)
            .ToArrayAsync(cancellationToken);

        List<TeamNotificationResponse> captainNotifications = await _dbContext.TournamentTeamJoinRequests
            .AsNoTracking()
            .Join(
                _dbContext.TournamentTeams.AsNoTracking(),
                request => request.TournamentTeamId,
                team => team.Id,
                (request, team) => new { Request = request, Team = team })
            .Where(row =>
                captainTeamIds.Contains(row.Request.TournamentTeamId)
                && row.Request.Status == TournamentTeamJoinRequestStatus.Pending)
            .OrderByDescending(row => row.Request.CreatedAt)
            .Select(row => new TeamNotificationResponse(
                row.Request.Id,
                "CaptainJoinRequest",
                row.Request.TournamentId,
                row.Request.TournamentTeamId,
                row.Team.Name,
                row.Request.PlayerId,
                string.Empty,
                string.Empty,
                row.Request.Status.ToString(),
                row.Request.CreatedAt,
                row.Request.UpdatedAt))
            .ToListAsync(cancellationToken);

        List<TeamNotificationResponse> playerNotifications = await _dbContext.TournamentTeamJoinRequests
            .AsNoTracking()
            .Join(
                _dbContext.TournamentTeams.AsNoTracking(),
                request => request.TournamentTeamId,
                team => team.Id,
                (request, team) => new { Request = request, Team = team })
            .Where(row =>
                row.Request.PlayerId == currentPlayerId
                && row.Request.Status != TournamentTeamJoinRequestStatus.Pending)
            .OrderByDescending(row => row.Request.UpdatedAt)
            .Take(10)
            .Select(row => new TeamNotificationResponse(
                row.Request.Id,
                "PlayerJoinRequestResult",
                row.Request.TournamentId,
                row.Request.TournamentTeamId,
                row.Team.Name,
                row.Request.PlayerId,
                string.Empty,
                string.Empty,
                row.Request.Status.ToString(),
                row.Request.CreatedAt,
                row.Request.UpdatedAt))
            .ToListAsync(cancellationToken);

        List<TeamNotificationResponse> notifications = captainNotifications
            .Concat(playerNotifications)
            .OrderByDescending(notification => notification.UpdatedAt)
            .ToList();

        Guid[] notificationPlayerIds = notifications
            .Select(notification => notification.PlayerId)
            .Distinct()
            .ToArray();

        Dictionary<Guid, Players.Domain.Player> players = await _playersDbContext.Players
            .AsNoTracking()
            .Where(player => notificationPlayerIds.Contains(player.Id))
            .ToDictionaryAsync(player => player.Id, cancellationToken);

        return Ok(Envelope<IReadOnlyList<TeamNotificationResponse>>.Ok(
            notifications
                .Select(notification =>
                    players.TryGetValue(notification.PlayerId, out Players.Domain.Player? player)
                        ? notification with
                        {
                            PlayerFirstName = player.FirstName,
                            PlayerLastName = player.LastName,
                        }
                        : notification)
                .ToList()));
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

    private async Task<IActionResult> ProcessJoinRequest(Guid requestId, bool approve, CancellationToken cancellationToken)
    {
        TournamentTeamJoinRequest? joinRequest = await _dbContext.TournamentTeamJoinRequests
            .FirstOrDefaultAsync(request => request.Id == requestId, cancellationToken);
        if (joinRequest is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamJoinRequestErrors.NotFound(requestId)));
        }

        TournamentTeam? team = await _dbContext.TournamentTeams
            .FirstOrDefaultAsync(team => team.Id == joinRequest.TournamentTeamId, cancellationToken);
        if (team is null)
        {
            return NotFound(Envelope.Fail(TournamentTeamErrors.NotFound(joinRequest.TournamentTeamId)));
        }

        if (!await CanManageTeam(team, cancellationToken))
        {
            return Error(TournamentTeamErrors.Forbidden);
        }

        Error? deadlineError = await GetDeadlineError(team.TournamentId, IsAdmin(), cancellationToken);
        if (deadlineError is not null)
        {
            return Error(deadlineError);
        }

        CSharpFunctionalExtensions.UnitResult<Error> processResult = approve
            ? joinRequest.Approve(_timeProvider)
            : joinRequest.Reject(_timeProvider);
        if (processResult.IsFailure)
        {
            return Error(processResult.Error);
        }

        if (approve)
        {
            bool alreadyInTeam = await _dbContext.TournamentTeamPlayers
                .AnyAsync(player => player.TournamentId == team.TournamentId && player.PlayerId == joinRequest.PlayerId, cancellationToken);
            if (alreadyInTeam)
            {
                return Error(TournamentTeamErrors.PlayerAlreadyInTournamentTeam);
            }

            Error? genderError = await GetRosterGenderError(team.TournamentId, team.Id, joinRequest.PlayerId, cancellationToken);
            if (genderError is not null)
            {
                return Error(genderError);
            }

            CSharpFunctionalExtensions.Result<TournamentTeamPlayer, Error> teamPlayerResult =
                TournamentTeamPlayer.Create(team.TournamentId, team.Id, joinRequest.PlayerId, isCaptain: false, _timeProvider);
            if (teamPlayerResult.IsFailure)
            {
                return Error(teamPlayerResult.Error);
            }

            await _dbContext.TournamentTeamPlayers.AddAsync(teamPlayerResult.Value, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<TournamentTeamJoinRequestResponse>.Ok(ToResponse(joinRequest)));
    }

    private async Task<bool> CanManageTeam(TournamentTeam team, CancellationToken cancellationToken)
    {
        if (IsAdmin())
        {
            return true;
        }

        CSharpFunctionalExtensions.Result<Players.Domain.Player, Error> currentPlayerResult = await GetCurrentPlayer(cancellationToken);
        return currentPlayerResult.IsSuccess && team.CaptainPlayerId == currentPlayerResult.Value.Id;
    }

    private async Task<Error?> GetRosterGenderError(Guid tournamentId, Guid? teamId, Guid playerId, CancellationToken cancellationToken)
    {
        string? tournamentType = await _tournamentsDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == tournamentId)
            .Select(tournament => tournament.TournamentType.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (tournamentType is null)
        {
            return SharedKernel.Error.NotFound("tournament.notFound", $"Tournament '{tournamentId}' was not found.", "tournamentId");
        }

        Players.Domain.Player? player = await _playersDbContext.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(player => player.Id == playerId, cancellationToken);
        if (player is null)
        {
            return Players.Domain.PlayerErrors.NotFound(playerId);
        }

        if (player.Gender is null)
        {
            return TournamentTeamErrors.PlayerGenderIsRequired;
        }

        if (string.Equals(tournamentType, nameof(TournamentTypes.WOMEN), StringComparison.Ordinal)
            && player.Gender != Players.Domain.PlayerGender.Female)
        {
            return TournamentTeamErrors.WomenTournamentRequiresFemale;
        }

        return null;
    }

    private async Task<CSharpFunctionalExtensions.Result<Players.Domain.Player, Error>> GetCurrentPlayer(CancellationToken cancellationToken)
    {
        Guid? currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return SharedKernel.Error.Authentication("auth.user.invalid", "Current user is invalid.");
        }

        Players.Domain.Player? player = await _playersDbContext.Players
            .FirstOrDefaultAsync(player => player.UserId == currentUserId, cancellationToken);

        return player is null
            ? SharedKernel.Error.NotFound("player.current.notFound", "Current user player profile was not found.")
            : player;
    }

    private Guid? GetCurrentUserId()
    {
        string? userIdValue = User.FindFirstValue(_identityOptions.ClaimsIdentity.UserIdClaimType);
        return Guid.TryParse(userIdValue, out Guid userId) ? userId : null;
    }

    private bool IsAdmin() => User.IsInRole(AuthRoleNames.ADMIN);

    private async Task<Error?> GetDeadlineError(Guid tournamentId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            return null;
        }

        DateTimeOffset? registrationDeadline = await _tournamentsDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == tournamentId)
            .Select(tournament => (DateTimeOffset?)tournament.RegistrationDeadline)
            .FirstOrDefaultAsync(cancellationToken);

        if (registrationDeadline is null)
        {
            return SharedKernel.Error.NotFound("tournament.notFound", $"Tournament '{tournamentId}' was not found.", "tournamentId");
        }

        return registrationDeadline <= _timeProvider.GetUtcNow()
            ? TournamentTeamErrors.RegistrationDeadlinePassed
            : null;
    }

    private static TournamentTeamResponse ToResponse(TournamentTeam team, int playersCount) =>
        new(
            team.Id,
            team.TournamentId,
            team.Name,
            team.CaptainPlayerId,
            team.Status.ToString(),
            team.PaymentStatus.ToString(),
            playersCount);

    private static TournamentTeamJoinRequestResponse ToResponse(TournamentTeamJoinRequest request) =>
        new(
            request.Id,
            request.TournamentId,
            request.TournamentTeamId,
            request.PlayerId,
            request.Status.ToString(),
            request.CreatedAt);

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
}
