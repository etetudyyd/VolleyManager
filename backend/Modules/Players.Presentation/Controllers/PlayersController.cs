using Auth.Contracts;
using System.Security.Claims;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Players.Infrastructure.Persistence;
using Players.Application.Features.Queries;
using Players.Application.Features.UseCases;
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
        [FromQuery] GetPlayersRequest request,
        [FromServices] IQueryHandler<PaginationResponse<PlayerResponse>, GetPlayersQuery> handler,
        CancellationToken cancellationToken)
    {
        PaginationResponse<PlayerResponse> response =
            await handler.Handle(new GetPlayersQuery(request), cancellationToken);

        return Ok(Envelope<PaginationResponse<PlayerResponse>>.Ok(response));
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

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentPlayer(
        [FromServices] PlayersDbContext dbContext,
        [FromServices] IOptions<IdentityOptions> identityOptions,
        CancellationToken cancellationToken)
    {
        string? userIdValue = User.FindFirstValue(identityOptions.Value.ClaimsIdentity.UserIdClaimType);
        if (!Guid.TryParse(userIdValue, out Guid userId))
        {
            return Error(SharedKernel.Error.Authentication("auth.user.invalid", "Current user is invalid."));
        }

        PlayerResponse? player = await dbContext.Players
            .AsNoTracking()
            .Where(player => player.UserId == userId)
            .Select(player => new PlayerResponse(
                player.Id,
                player.UserId,
                player.FirstName,
                player.LastName,
                player.BirthDate,
                player.Position == null ? null : player.Position.ToString()))
            .FirstOrDefaultAsync(cancellationToken);

        return player is null
            ? Error(Players.Domain.PlayerErrors.NotFound(userId))
            : Ok(Envelope<PlayerResponse>.Ok(player));
    }

    [HttpPost]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePlayerRequest request,
        [FromServices] ICommandHandler<PlayerResponse, CreatePlayerCommand> handler,
        CancellationToken cancellationToken)
    {
        Result<PlayerResponse, Error> result = await handler.Handle(CreatePlayerCommandMapper.FromRequest(request), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AuthRoleNames.ADMIN)]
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
    [Authorize(Roles = AuthRoleNames.ADMIN)]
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
