using System.Security.Claims;
using Auth.Contracts;
using Auth.Application.Features.UseCases;
using Auth.Contracts.Requests;
using Auth.Contracts.Responses;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SharedKernel;

namespace Auth.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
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
    public async Task<IActionResult> GetCurrentUser(
        [FromServices] IOptions<IdentityOptions> identityOptions,
        [FromServices] UserManager<Auth.Infrastructure.Security.ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        IdentityOptions options = identityOptions.Value;
        string? userIdValue = User.FindFirstValue(options.ClaimsIdentity.UserIdClaimType);
        if (!Guid.TryParse(userIdValue, out Guid userId))
        {
            return Error(SharedKernel.Error.Authentication("auth.token.invalid", "Access token is invalid."));
        }

        Auth.Infrastructure.Security.ApplicationUser? user = await userManager.Users
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error(SharedKernel.Error.Authentication("auth.user.notFound", "Current user was not found."));
        }

        IList<string> roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            roles = [AuthRoleNames.USER];
        }

        return Ok(Envelope<UserResponse>.Ok(new UserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            roles.ToArray())));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateCurrentUser(
        [FromBody] UpdateCurrentUserRequest request,
        [FromServices] IOptions<IdentityOptions> identityOptions,
        [FromServices] UserManager<Auth.Infrastructure.Security.ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
        {
            return Error(SharedKernel.Error.Validation("auth.profile.name.required", "First name and last name are required."));
        }

        IdentityOptions options = identityOptions.Value;
        string? userIdValue = User.FindFirstValue(options.ClaimsIdentity.UserIdClaimType);
        if (!Guid.TryParse(userIdValue, out Guid userId))
        {
            return Error(SharedKernel.Error.Authentication("auth.token.invalid", "Access token is invalid."));
        }

        Auth.Infrastructure.Security.ApplicationUser? user = await userManager.Users
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error(SharedKernel.Error.Authentication("auth.user.notFound", "Current user was not found."));
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.UpdatedAt = DateTimeOffset.UtcNow;

        IdentityResult updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return Error(SharedKernel.Error.Validation(updateResult.Errors.Select(error =>
                new ErrorMessage(error.Code, error.Description))));
        }

        IList<string> roles = await userManager.GetRolesAsync(user);
        return Ok(Envelope<UserResponse>.Ok(new UserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            roles.Count == 0 ? [AuthRoleNames.USER] : roles.ToArray())));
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
