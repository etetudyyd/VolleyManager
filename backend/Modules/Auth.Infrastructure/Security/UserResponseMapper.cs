using Auth.Contracts.Responses;

namespace Auth.Infrastructure.Security;

internal static class UserResponseMapper
{
    public static UserResponse FromUser(ApplicationUser user) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName);
}
