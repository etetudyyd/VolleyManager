using Auth.Application.Abstractions;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Auth.Application.Features.UseCases;

public sealed record LogoutCommand : ICommand;

public sealed class LogoutHandler : ICommandHandler<LogoutCommand>
{
    private readonly IUserSignOutService _signOutService;

    public LogoutHandler(IUserSignOutService signOutService)
    {
        _signOutService = signOutService;
    }

    public async Task<UnitResult<Error>> Handle(
        LogoutCommand command,
        CancellationToken cancellationToken = default)
    {
        await _signOutService.SignOutAsync();
        return UnitResult.Success<Error>();
    }
}
