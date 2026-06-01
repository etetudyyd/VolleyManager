using System.Security.Claims;
using Auth.Application.Features.UseCases;
using Auth.Contracts.Requests;
using Auth.Contracts.Responses;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SharedKernel;

namespace Auth.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const int FULL_NAME_PARTS_LIMIT = 2;

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterUserRequest request,
        [FromServices] ICommandHandler<AuthResponse, RegisterUserCommand> handler,
        CancellationToken cancellationToken)
    {
        Result<AuthResponse, Error> result =
            await handler.Handle(RegisterUserCommandMapper.FromRequest(request), cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        [FromServices] ICommandHandler<AuthResponse, LoginCommand> handler,
        CancellationToken cancellationToken)
    {
        Result<AuthResponse, Error> result =
            await handler.Handle(LoginCommandMapper.FromRequest(request), cancellationToken);

        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromServices] ICommandHandler<LogoutCommand> handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(new LogoutCommand(), cancellationToken);
        return result.IsSuccess ? NoContent() : Error(result.Error);
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult GetCurrentUser(
        [FromServices] IOptions<IdentityOptions> identityOptions)
    {
        IdentityOptions options = identityOptions.Value;
        string? userIdValue = User.FindFirstValue(options.ClaimsIdentity.UserIdClaimType);
        if (!Guid.TryParse(userIdValue, out Guid userId))
        {
            return Error(SharedKernel.Error.Authentication("auth.token.invalid", "Access token is invalid."));
        }

        string email = User.FindFirstValue(options.ClaimsIdentity.EmailClaimType)
            ?? User.FindFirstValue("email")
            ?? string.Empty;
        string fullName = User.FindFirstValue("name") ?? string.Empty;
        string[] nameParts = fullName.Split(' ', FULL_NAME_PARTS_LIMIT, StringSplitOptions.RemoveEmptyEntries);
        string firstName = nameParts.Length > 0 ? nameParts[0] : string.Empty;
        string lastName = nameParts.Length > 1 ? nameParts[1] : string.Empty;

        return Ok(Envelope<UserResponse>.Ok(new UserResponse(userId, email, firstName, lastName)));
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
