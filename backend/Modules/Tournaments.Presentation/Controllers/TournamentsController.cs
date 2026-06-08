using Core.Abstractions;
using CSharpFunctionalExtensions;
using Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using Tournaments.Application.Features.Queries;
using Tournaments.Application.Features.UseCases;
using Tournaments.Contracts.Requests;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;
using Tournaments.Infrastructure.Persistence;


namespace Tournaments.Presentation.Controllers;

[ApiController]
[Route("api/tournaments")]
public sealed class TournamentsController : ControllerBase
{
    private readonly TournamentsDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public TournamentsController(TournamentsDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    [HttpPost]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    [ProducesResponseType(typeof(Envelope<CreateTournamentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTournamentRequest request,
        [FromServices] ICommandHandler<CreateTournamentResponse, CreateTournamentCommand> handler,
        CancellationToken cancellationToken)
    {
        CreateTournamentCommand command = CreateTournamentCommandMapper.FromRequest(request);
        Result<CreateTournamentResponse, Error> result = await handler.Handle(command, cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(Envelope<PaginationResponse<TournamentListItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetTournamentsRequest request,
        [FromServices] IQueryHandler<PaginationResponse<TournamentListItemResponse>, GetTournamentsQuery> handler,
        CancellationToken cancellationToken)
    {
        PaginationResponse<TournamentListItemResponse> response =
            await handler.Handle(new GetTournamentsQuery(request), cancellationToken);

        return Ok(Envelope<PaginationResponse<TournamentListItemResponse>>.Ok(response));
    }

    [HttpGet("dictionary")]
    [ProducesResponseType(typeof(Envelope<PaginationResponse<TournamentItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetTournamentsDictionary(
        [FromServices] IQueryHandler<PaginationResponse<TournamentItemDto>, GetTournamentsDictionaryQuery> handler,
        [FromQuery] GetTournamentsDictionaryRequest request,
        CancellationToken cancellationToken)
    {
        PaginationResponse<TournamentItemDto> response =
            await handler.Handle(new GetTournamentsDictionaryQuery(request), cancellationToken);

        return Ok(Envelope<PaginationResponse<TournamentItemDto>>.Ok(response));
    }

    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(Envelope<TournamentDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetBySlug(
        string slug,
        [FromServices] IQueryHandlerWithResult<TournamentDetailsResponse, GetTournamentDetailsQuery> handler,
        CancellationToken cancellationToken)
    {
        Result<TournamentDetailsResponse, Error> result =
            await handler.Handle(new GetTournamentDetailsQuery(slug), cancellationToken);

        return ToActionResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    [ProducesResponseType(typeof(Envelope<TournamentDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] CreateTournamentRequest request,
        CancellationToken cancellationToken)
    {
        Tournament? tournament = await _dbContext.Tournaments.FirstOrDefaultAsync(tournament => tournament.Id == id, cancellationToken);
        if (tournament is null)
        {
            return Error(TournamentErrors.NotFound(id.ToString()));
        }

        UnitResult<Error> updateResult = tournament.UpdateDetails(
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            request.RegistrationDeadline,
            request.MaxTeams,
            request.MaxPlayersPerTeam,
            request.MaxGroupsPerTeam,
            request.TournamentType,
            request.RegistrationFee,
            _timeProvider);
        if (updateResult.IsFailure)
        {
            return Error(updateResult.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<TournamentDetailsResponse>.Ok(ToDetailsResponse(tournament)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Tournament? tournament = await _dbContext.Tournaments.FirstOrDefaultAsync(tournament => tournament.Id == id, cancellationToken);
        if (tournament is null)
        {
            return Error(TournamentErrors.NotFound(id.ToString()));
        }

        _dbContext.Tournaments.Remove(tournament);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateTournamentStatusRequest request,
        CancellationToken cancellationToken)
    {
        Tournament? tournament = await _dbContext.Tournaments.FirstOrDefaultAsync(tournament => tournament.Id == id, cancellationToken);
        if (tournament is null)
        {
            return Error(TournamentErrors.NotFound(id.ToString()));
        }

        if (!Enum.TryParse(request.Status, ignoreCase: true, out TournamentStatus status))
        {
            return Error(SharedKernel.Error.Validation("tournament.status.invalid", "Tournament status is invalid.", "status"));
        }

        UnitResult<Error> result = tournament.SetStatus(status, _timeProvider);
        if (result.IsFailure)
        {
            return Error(result.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<TournamentDetailsResponse>.Ok(ToDetailsResponse(tournament)));
    }

    [HttpPost("sync-statuses")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> SyncStatuses(CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        List<Tournament> tournaments = await _dbContext.Tournaments
            .Where(tournament => tournament.Status != TournamentStatus.Archived)
            .ToListAsync(cancellationToken);

        int changed = 0;
        foreach (Tournament tournament in tournaments)
        {
            if (tournament.ApplyDateStatus(now, _timeProvider))
            {
                changed++;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(Envelope<object>.Ok(new { changed }));
    }

    private IActionResult ToActionResult<TValue>(Result<TValue, Error> result)
    {
        return result.IsSuccess
            ? Ok(Envelope<TValue>.Ok(result.Value))
            : Error(result.Error);
    }

    private ObjectResult Error(Error error)
    {
        return StatusCode(GetStatusCode(error.Type), Envelope.Fail(error));
    }

    private static int GetStatusCode(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.VALIDATION => StatusCodes.Status400BadRequest,
            ErrorType.NOT_FOUND => StatusCodes.Status404NotFound,
            ErrorType.CONFLICT => StatusCodes.Status409Conflict,
            ErrorType.FAILURE => StatusCodes.Status500InternalServerError,
            ErrorType.AUTHENTICATION => StatusCodes.Status401Unauthorized,
            ErrorType.AUTHORIZATION => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };

    private static TournamentDetailsResponse ToDetailsResponse(Tournament tournament) =>
        new()
        {
            Id = tournament.Id,
            Slug = tournament.Slug.Value,
            Title = tournament.Title.Value,
            Description = tournament.Description,
            Status = tournament.Status.ToString(),
            StartsAt = tournament.StartsAt,
            EndsAt = tournament.EndsAt,
            RegistrationDeadline = tournament.RegistrationDeadline,
            MaxTeams = tournament.AmountOfTeamsValid.Value,
            MaxPlayersPerTeam = tournament.PlayersPerTeamValid.Value,
            MaxGroupsPerTeam = tournament.GroupsPerTeamValid.Value,
            TournamentType = tournament.TournamentType.Value,
            RegistrationFee = tournament.RegistrationFee.Value,
        };
}
