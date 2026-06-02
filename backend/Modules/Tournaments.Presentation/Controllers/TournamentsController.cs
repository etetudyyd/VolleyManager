using Core.Abstractions;
using CSharpFunctionalExtensions;
using Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;
using Tournaments.Application.Features.Queries;
using Tournaments.Application.Features.UseCases;
using Tournaments.Contracts.Requests;
using Tournaments.Contracts.Responses;


namespace Tournaments.Presentation.Controllers;

[ApiController]
[Route("api/tournaments")]
public sealed class TournamentsController : ControllerBase
{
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
}
