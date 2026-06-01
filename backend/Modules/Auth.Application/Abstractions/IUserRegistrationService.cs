using Auth.Contracts.Responses;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Auth.Application.Abstractions;

public interface IUserRegistrationService
{
    Task<Result<AuthResponse, Error>> RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        CancellationToken cancellationToken);
}
