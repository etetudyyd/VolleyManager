using System.Security.Claims;
using Auth.Application.Abstractions;
using Auth.Contracts.Responses;
using Auth.Domain;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SharedKernel;

namespace Auth.Infrastructure.Security;

public sealed class IdentityUserSignInService : IUserSignInService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IdentityOptions _identityOptions;

    public IdentityUserSignInService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<IdentityOptions> identityOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _identityOptions = identityOptions.Value;
    }

    public async Task<Result<AuthResponse, Error>> SignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = _userManager.NormalizeEmail(email.Trim());
        ApplicationUser? user = await _userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return UserErrors.InvalidCredentials;
        }

        SignInResult checkResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (!checkResult.Succeeded)
        {
            if (checkResult.IsLockedOut || await _userManager.IsLockedOutAsync(user))
            {
                DateTimeOffset? lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
                return UserErrors.LockedOut(lockoutEnd);
            }

            int failedAttempts = await _userManager.GetAccessFailedCountAsync(user);
            int remainingAttempts = Math.Max(
                0,
                _identityOptions.Lockout.MaxFailedAccessAttempts - failedAttempts);

            return UserErrors.InvalidCredentialsWithRemainingAttempts(remainingAttempts);
        }

        string securityStamp = await _userManager.GetSecurityStampAsync(user);
        Claim[] claims =
        [
            new("sub", user.Id.ToString()),
            new(_identityOptions.ClaimsIdentity.UserIdClaimType, user.Id.ToString()),
            new("email", user.Email ?? string.Empty),
            new(_identityOptions.ClaimsIdentity.EmailClaimType, user.Email ?? string.Empty),
            new("name", $"{user.FirstName} {user.LastName}".Trim()),
            new(_identityOptions.ClaimsIdentity.UserNameClaimType, user.UserName ?? user.Email ?? string.Empty),
            new(_identityOptions.ClaimsIdentity.SecurityStampClaimType, securityStamp),
        ];

        AuthenticationProperties properties = new()
        {
            IsPersistent = true,
        };

        await _signInManager.SignInWithClaimsAsync(user, properties, claims);

        IList<string> roles = await _userManager.GetRolesAsync(user);

        return new AuthResponse(UserResponseMapper.FromUser(user, roles.ToArray()));
    }
}
