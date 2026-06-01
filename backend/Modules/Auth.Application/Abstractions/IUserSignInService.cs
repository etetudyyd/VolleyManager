using Auth.Contracts.Responses;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Auth.Application.Abstractions;

public interface IUserSignInService
{
    Task<Result<AuthResponse, Error>> SignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken);
}
