using Auth.Application.Abstractions;
using Auth.Contracts.Requests;
using Auth.Contracts.Responses;
using Core.Abstractions;
using CSharpFunctionalExtensions;
using FluentValidation;
using SharedKernel;

namespace Auth.Application.Features.UseCases;

public sealed record LoginCommand(string Email, string Password) : ICommand;

public static class LoginCommandMapper
{
    public static LoginCommand FromRequest(LoginRequest request) =>
        new(request.Email, request.Password);
}

public sealed class LoginHandler : ICommandHandler<AuthResponse, LoginCommand>
{
    private readonly IValidator<LoginCommand> _validator;
    private readonly IUserSignInService _signInService;

    public LoginHandler(
        IValidator<LoginCommand> validator,
        IUserSignInService signInService)
    {
        _validator = validator;
        _signInService = signInService;
    }

    public async Task<Result<AuthResponse, Error>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Error.Validation(validationResult.Errors.Select(error =>
                new ErrorMessage(error.ErrorCode, error.ErrorMessage, error.PropertyName)));
        }

        return await _signInService.SignInAsync(command.Email, command.Password, cancellationToken);
    }
}

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(AuthValidationConstants.EMAIL_MAX_LENGTH);

        RuleFor(command => command.Password)
            .NotEmpty()
            .MaximumLength(AuthValidationConstants.PASSWORD_MAX_LENGTH);
    }
}
