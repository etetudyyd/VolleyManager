using Auth.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Auth.Infrastructure.Security;

public sealed class IdentityUserSignOutService : IUserSignOutService
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public IdentityUserSignOutService(SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    public async Task SignOutAsync() =>
        await _signInManager.SignOutAsync();
}
