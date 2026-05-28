using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Players.Application.Features.CreatePlayer;
using Players.Application.Features.DeletePlayer;
using Players.Application.Features.GetPlayerDetails;
using Players.Application.Features.GetPlayers;
using Players.Application.Features.UpdatePlayer;
using Players.Contracts.Requests;
using Players.Contracts.Responses;
using SharedKernel;

namespace Players.Presentation.Controllers;

[ApiController]
[Route("api/players")]
public sealed class PlayersController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromServices] IQueryHandler<GetPlayersResponse, GetPlayersQuery> handler,
        CancellationToken cancellationToken)
    {
        GetPlayersResponse response = await handler.Handle(new GetPlayersQuery(), cancellationToken);
        return Ok(Envelope<GetPlayersResponse>.Ok(response));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromServices] IQueryHandlerWithResult<PlayerResponse, GetPlayerDetailsQuery> handler,
        CancellationToken cancellationToken)
    {
        Result<PlayerResponse, Error> result = await handler.Handle(new GetPlayerDetailsQuery(id), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePlayerRequest request,
        [FromServices] ICommandHandler<PlayerResponse, CreatePlayerCommand> handler,
        CancellationToken cancellationToken)
    {
        Result<PlayerResponse, Error> result = await handler.Handle(CreatePlayerCommandMapper.FromRequest(request), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePlayerRequest request,
        [FromServices] ICommandHandler<PlayerResponse, UpdatePlayerCommand> handler,
        CancellationToken cancellationToken)
    {
        Result<PlayerResponse, Error> result = await handler.Handle(UpdatePlayerCommandMapper.FromRequest(id, request), cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromServices] ICommandHandler<DeletePlayerCommand> handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(new DeletePlayerCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : Error(result.Error);
    }

    private IActionResult ToActionResult<TValue>(Result<TValue, Error> result) =>
        result.IsSuccess ? Ok(Envelope<TValue>.Ok(result.Value)) : Error(result.Error);

    private ObjectResult Error(Error error) =>
        StatusCode(GetStatusCode(error.Type), Envelope.Fail(error));

    private static int GetStatusCode(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.VALIDATION => StatusCodes.Status400BadRequest,
            ErrorType.NOT_FOUND => StatusCodes.Status404NotFound,
            ErrorType.CONFLICT => StatusCodes.Status409Conflict,
            ErrorType.AUTHENTICATION => StatusCodes.Status401Unauthorized,
            ErrorType.AUTHORIZATION => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };
}
