using Auth.Application.Abstractions;
using Auth.Contracts.Responses;
using Auth.Domain;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Infrastructure.Security;

public sealed class IdentityUserRegistrationService : IUserRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public IdentityUserRegistrationService(
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AuthResponse, Error>> RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        CancellationToken cancellationToken)
    {
        string trimmedEmail = email.Trim();
        string normalizedEmail = _userManager.NormalizeEmail(trimmedEmail);
        ApplicationUser? existingUser = await _userManager.Users
            .FirstOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);

        if (existingUser is not null)
        {
            return UserErrors.EmailAlreadyExists;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        ApplicationUser user = new()
        {
            Id = Guid.CreateVersion7(),
            UserName = trimmedEmail,
            Email = trimmedEmail,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };

        IdentityResult createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return UserErrors.RegistrationFailed(createResult.Errors.Select(error =>
                new ErrorMessage(error.Code, error.Description)));
        }

        return new AuthResponse(UserResponseMapper.FromUser(user));
    }
}
